
using Azure;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Job.EAP;
using Microsoft.Extensions.Options;
using Secs4Net;
using SqlSugar.Extensions;
using System.Data;
using System.Formats.Tar;
using System.Reflection;
using System.Windows;
using ConnectionState = Secs4Net.ConnectionState;

namespace JZNB.AOI.EAP
{

    public class EAPEntry
    {
        public string ModuleName { get; set; } = "EAP";

        private static EAPEntry instance;
        private EAPEntry() { }

        private static object locker = new object();

        public static EAPEntry Instance
        {
            get
            {
                if (instance == null)
                {
                    lock (locker)
                    {
                        if (instance == null)
                        {
                            instance = new EAPEntry();
                        }
                    }
                }
                return instance;

            }
        }

        private SecsGem? secsGem;
        private HsmsConnection? connector;
        private readonly ISecsGemLogger logger = new SecsLogger();

        private CancellationTokenSource CTS = new();

        private eControlState _EAPState;

        public eControlState EAPState
        {
            get { return _EAPState; }
            set
            {
                if (_EAPState != value)
                {
                    _EAPState = value;
                    WeakReferenceMessenger.Default.Send<object, string>(value, Commons.TOKEN_UPDATE_HOST);
                    var vid = GlobalData.EAPVariables.Where(m => m.Name == eVariableName.ControlState.ToString()).First();
                    if (vid != null)
                    {
                        vid.Value = ((int)value).ToString();
                    }
                }

            }
        }

        public async Task StartAsync()
        {
            secsGem?.Dispose();

            if (connector is not null)
            {
                await connector.DisposeAsync();
            }

            var options = Options.Create(new SecsGemOptions
            {
                IsActive = false,
                IpAddress = "127.0.0.1",
                Port = 5000,
                SocketReceiveBufferSize = 65535,
                DeviceId = 1,
                LinkTestInterval = 5000,

            });

            connector = new HsmsConnection(options, logger);
            connector.LinkTestEnabled = true;
            connector.ConnectionChanged += Connector_ConnectionChanged;
            secsGem = new SecsGem(options, connector, logger);
            connector.Start(CTS.Token);
            StartHandleMessageAsync();

        }



        private async Task StartHandleMessageAsync()
        {
            try
            {
                LogService.Instance.Debug($"{MethodBase.GetCurrentMethod()?.Name} start", ModuleName);
                await foreach (var primaryMessage in secsGem!.GetPrimaryMessageAsync(CTS.Token))
                {                   
                    HandleMessage(primaryMessage);
                }
            }
            catch (OperationCanceledException ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }


        private async void HandleMessage(PrimaryMessageWrapper wrapper)
        {
            try
            {
                LogService.Instance.Debug($"{MethodBase.GetCurrentMethod()?.Name} start", ModuleName);
                byte stream = wrapper.PrimaryMessage.S;
                if (EAPState == eControlState.OFFLINE)
                {
                    LogService.Instance.Warn($"EAPState is {EAPState}");
                    if (stream != 1)
                    {
                        return;
                    }
                }
                switch (stream)
                {
                    case 1:
                        await HandleStream1MessageAsync(wrapper);
                        break;
                    default:
                        break;
                }


            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        private async Task HandleStream1MessageAsync(PrimaryMessageWrapper wrapper)
        {
            try
            {
                byte S = wrapper.PrimaryMessage.S;
                byte F = wrapper.PrimaryMessage.F;
               
                var response = new SecsMessage(S, (byte)(F + 1), false);
                switch (F)
                {
                    case 1:
                    //Are you Threre
                    case 13:
                        //Establish Communications Request
                        var version = Assembly.GetExecutingAssembly().GetName()?.Version?.ToString();
                        response.SecsItem = Item.L(
                                        Item.A("JZNB EAP"),
                                        Item.A($"V{version}")
                                    );
                        break;
                    case 3:
                        //Selected Equipment Status Request                       
                        response.SecsItem = GetSVItem(wrapper);
                        break;
                    case 11:
                        //Status Variable Namelist Request
                        response.SecsItem = GetSVNames();
                        break;
                    case 15:
                        //Request OFF-LINE
                        EAPState = eControlState.OFFLINE;
                        break;
                    case 17:
                        //Request ON-LINE
                        EAPState = eControlState.ONLINEREMOTE;
                        break;
                    case 21:
                        //Data Variable Namelist Request
                        response.SecsItem = GetDVNames();
                        break;
                    case 23:
                        //Collection Event Namelist Request
                        response.SecsItem = GetCENames();
                        break;
                    default:
                        break;
                }
                await wrapper.TryReplyAsync(response, CTS.Token);


            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }

        }
        private Item GetSVItem(PrimaryMessageWrapper wrapper)
        {
            var ids = wrapper.PrimaryMessage.SecsItem!.Items.Select(m => m.FirstValue<UInt32>()).ToList();
            List<Item> items = new List<Item>();
            for (int i = 0; i < ids.Count; i++)
            {
                var tmp = GetVID((int)ids[i]);
                if (tmp == null)
                {
                    LogService.Instance.Warn("Can not find ID:", ids[i].ToString());
                    continue;
                }
                items.Add(tmp);
            }
            return Item.L(items);
        }

        private Item GetSVNames()
        {
            var names = GlobalData.EAPVariables.Where(m => m.Type == eVariableType.SV.ToString()).Select(m => m.Name).ToList();
            List<Item> items = new List<Item>();
            foreach (var name in names)
            {
                items.Add(Item.A(name));
            }
            return Item.L(items);
        }

        private Item GetDVNames()
        {
            var names = GlobalData.EAPVariables.Where(m=>m.Type == eVariableType.DV.ToString()).Select(m => m.Name).ToList();
            List<Item> items = new List<Item>();
            foreach (var name in names)
            {
                items.Add(Item.A(name));
            }
            return Item.L(items);
        }

        private Item GetCENames()
        {
            var names = GlobalData.EAPEvents.Where(m => m.Enable).Select(m => m.Name).ToList();
            List<Item> items = new List<Item>();
            foreach (var name in names)
            {
                items.Add(Item.A(name));
            }
            return Item.L(items);
        }
        private Item? GetVID(int id)
        {
            Item? item = null;
            var vid = GlobalData.EAPVariables.FirstOrDefault(m => m.VarID == id);
            if (vid != null)
            {

                var format = (SecsFormat)Enum.Parse(typeof(SecsFormat), vid.ValueFormat);
                switch (format)
                {
                    case SecsFormat.I1:
                        item = Item.I1(Convert.ToSByte(vid.Value));
                        break;
                    case SecsFormat.I2:
                        item = Item.I2(Convert.ToInt16(vid.Value));
                        break;
                    case SecsFormat.I4:
                        item = Item.I4(Convert.ToInt16(vid.Value));
                        break;
                    case SecsFormat.I8:
                        item = Item.I8(Convert.ToInt32(vid.Value));
                        break;
                    case SecsFormat.U1:
                        item = Item.U1(Convert.ToByte(vid.Value));
                        break;
                    case SecsFormat.U2:
                        item = Item.U2(Convert.ToUInt16(vid.Value));
                        break;
                    case SecsFormat.U4:
                        item = Item.U4(Convert.ToUInt32(vid.Value));
                        break;
                    case SecsFormat.U8:
                        item = Item.U8(Convert.ToUInt64(vid.Value));
                        break;

                    case SecsFormat.F4:
                        item = Item.F4((float)Convert.ToDouble(vid.Value));
                        break;
                    case SecsFormat.F8:
                        item = Item.F8(Convert.ToDouble(vid.Value));
                        break;
                    case SecsFormat.Boolean:
                        item = Item.Boolean(Convert.ToBoolean(vid.Value));
                        break;
                    default:
                        item = Item.A(vid.Value);
                        break;
                }
            }
            return item;
        }
        private void Connector_ConnectionChanged(object? sender, ConnectionState e)
        {
            LogService.Instance.Debug($"{connector!.State.ToString()}", ModuleName);
            var state = connector!.State;
            switch (state)
            {
                case ConnectionState.Selected:
                    EAPState = eControlState.ONLINEREMOTE;
                    Commons.EAPRemote = true;
                    break;
                case ConnectionState.Connected:
                    EAPState = eControlState.ONLINELOCAL;
                    break;
                default:
                    EAPState = eControlState.OFFLINE;
                    Commons.EAPRemote = false;
                    break;

            }

        }
    }

}
