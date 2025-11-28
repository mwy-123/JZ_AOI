
using Azure;
using CommunityToolkit.Mvvm.Messaging;
using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Job.EAP;
using Microsoft.Extensions.Options;
using Secs4Net;
using Secs4Net.Json;
using Secs4Net.Sml;
using SqlSugar.Extensions;
using System.CodeDom;
using System.Data;
using System.Formats.Tar;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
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

        private eControlState _ControlState;

        public eControlState ControlState
        {
            get { return _ControlState; }
            set
            {
                if (_ControlState != value)
                {
                    _ControlState = value;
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
                if (ControlState == eControlState.OFFLINE)
                {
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
                    case 2:
                        await HandleStream2MessageAsync(wrapper);
                        break;
                    case 3:
                        await HandleStream3MessageAsync(wrapper);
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
        private async Task HandleStream3MessageAsync(PrimaryMessageWrapper wrapper)
        {
            try
            {
                byte S = wrapper.PrimaryMessage.S;
                byte F = wrapper.PrimaryMessage.F;

                var response = new SecsMessage(S, (byte)(F + 1), false);
                switch (F)
                {
                    case 17:
                        response.SecsItem = Item.L
                            (
                            Item.U1(0),
                            Item.L()
                            );
                        CarrierAction(wrapper);                       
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
        private void CarrierAction(PrimaryMessageWrapper wrapper)
        {
            Task.Run(() =>
            {
                var count = wrapper.PrimaryMessage.SecsItem!.Items.Count();
                if (count != 5)
                {
                    LogService.Instance.Error("Format is not correct", ModuleName);
                    return;
                }
                var cmd = wrapper.PrimaryMessage.SecsItem!.Items[1].GetString();
                var carrierID = wrapper.PrimaryMessage.SecsItem!.Items[2].GetString();
                var loadPortNum = wrapper.PrimaryMessage.SecsItem!.Items[3].FirstValue<byte>();
                var tuple = new Tuple<string, string, byte>(cmd, carrierID, loadPortNum);
                count = wrapper.PrimaryMessage.SecsItem!.Items[4].Count;

                if (count == 0)
                {                  
                    //未带有SlotMap
                    WeakReferenceMessenger.Default.Send<Tuple<string, string, byte>, string>(tuple, Commons.TOKEN_OPEN_CARRIER);
                    return;
                }
                else
                {
                    //带有SlotMap
                    GetSlotMaps(wrapper);
                }


            });

        }

        private void GetSlotMaps(PrimaryMessageWrapper wrapper)
        {
            var count = wrapper.PrimaryMessage.SecsItem!.Items[4].Count;
            if (count != 5)
            {
                LogService.Instance.Error("SlotMap Format is Error", ModuleName);
                return;
            }
            var i = 1;
            for (; i <= 25; i++)
            {
                GlobalData.EAPSlotMaps.Add(new SlotMap()
                {
                    SlotNumber = i,
                });
            }

            Item item = null;
            bool result = false;
            for (i = 0; i < 25; i++)
            {
                item = wrapper.PrimaryMessage.SecsItem!.Items[4][i][0];
                if (item.GetString().ToUpper() == "SLOTMAP")
                {
                    result = true;
                    break;
                }
            }
            if (!result)
            {
                LogService.Instance.Error("Can not find SlotMap", ModuleName);
                return;
            }
            item = wrapper.PrimaryMessage.SecsItem!.Items[4][i][1];
            for (i = 0; i < item.Count; i++)
            {
                var slotmap = GlobalData.EAPSlotMaps[i];
                var subItem = item.Items[i];
                var num = subItem.FirstValue<byte>();
                if (num == 3)
                {
                    slotmap.Presence = true;
                }
            }
            result = false;
            for (i = 0; i < 25; i++)
            {
                item = wrapper.PrimaryMessage.SecsItem!.Items[4][i][0];
                if (item.GetString().ToUpper() == "CONTENTMAP")
                {
                    result = true;
                    break;
                }
            }
            if (!result)
            {
                LogService.Instance.Error("Can not find CONTENTMAP", ModuleName);
                return;
            }
            item = wrapper.PrimaryMessage.SecsItem!.Items[4][i][1];
            for (i = 0; i < 25; i++)
            {
                var slotmap = GlobalData.EAPSlotMaps[i];
                slotmap.Lot = item.Items[i][0].GetString();
                slotmap.WaferID = item.Items[i][1].GetString();

            }

        }
        private async Task HandleStream2MessageAsync(PrimaryMessageWrapper wrapper)
        {
            try
            {
                byte S = wrapper.PrimaryMessage.S;
                byte F = wrapper.PrimaryMessage.F;

                var response = new SecsMessage(S, (byte)(F + 1), false);
                switch (F)
                {
                    case 41:
                        //Host Command Send
                        //相当于深拷贝一个Item
                        var message = wrapper.PrimaryMessage.ToSml().ToSecsMessage();
                        response.SecsItem = message.SecsItem;
                        response.SecsItem!.Items[0] = Item.B(0);
                        HostCommandSend(wrapper);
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

        private void HostCommandSend(PrimaryMessageWrapper wrapper)
        {
            Task.Run(() =>
            {
                var count = wrapper.PrimaryMessage.SecsItem!.Items.Count();
                if (count != 2)
                {
                    LogService.Instance.Error("Format is not correct", ModuleName);
                    return;
                }

                var cmd = wrapper.PrimaryMessage.SecsItem!.Items[0].GetString();
                if (!Enum.TryParse<eHostCommand>(cmd, out eHostCommand hostCommand))
                {
                    LogService.Instance.Error("The Host Command is not correct", ModuleName);
                    return;
                }
               
                if (hostCommand == eHostCommand.PP_SELECT)
                {
                    Item item = wrapper.PrimaryMessage.SecsItem!.Items[1];
                    bool result = false;
                    int i = 0;

                    for (; i < item.Count; i++)
                    {
                        var subItem = item[i][0];
                        if (subItem.GetString().ToUpper() == "PPID")
                        {
                            result = true;
                            break;
                        }
                    }
                    if (!result)
                    {
                        LogService.Instance.Error("Can not find PPID", ModuleName);
                        return;
                    }
                    item = wrapper.PrimaryMessage.SecsItem!.Items[1][i][1];
                    GlobalData.EAPRecipe = item.GetString();
                }
                else if (hostCommand == eHostCommand.START)
                {
                    Item item = wrapper.PrimaryMessage.SecsItem!.Items[1];
                    bool result = false;
                    int i = 0;

                    for (; i < item.Count; i++)
                    {
                        var subItem = item[i][0];
                        if (subItem.GetString().ToUpper() == "LOTID")
                        {
                            result = true;
                            break;
                        }
                    }
                    if (!result)
                    {
                        LogService.Instance.Error("Can not find LOTID", ModuleName);
                        return;
                    }
                    item = wrapper.PrimaryMessage.SecsItem!.Items[1][i][1];
                    GlobalData.EAPLot = item.GetString();
                    WeakReferenceMessenger.Default.Send<string, string>("", Commons.TOKEN_RUN_JOB_S2F41);

                }




            });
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
                        response.SecsItem = GetSVInfo();
                        break;
                    case 15:
                        //Request OFF-LINE
                        ControlState = eControlState.OFFLINE;
                        break;
                    case 17:
                        //Request ON-LINE
                        ControlState = eControlState.ONLINEREMOTE;
                        break;
                    case 21:
                        //Data Variable Namelist Request
                        response.SecsItem = GetDVInfo();
                        break;
                    case 23:
                        //Collection Event Namelist Request
                        response.SecsItem = GetCEInfo();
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

        private Item GetSVInfo()
        {
            var svs = GlobalData.EAPVariables.Where(m => m.Type == eVariableType.SV.ToString()).ToList();
            List<Item> items = new List<Item>();
            foreach (var sv in svs)
            {
                items.Add(Item.L
                    (
                        Item.U4((uint)sv.VarID),
                        Item.A(sv.Name),
                        Item.A(sv.Unit)
                    ));
            }
            return Item.L(items);
        }

        private Item GetDVInfo()
        {
            var dvs = GlobalData.EAPVariables.Where(m => m.Type == eVariableType.DV.ToString()).ToList();
            List<Item> items = new List<Item>();
            foreach (var dv in dvs)
            {
                items.Add(Item.L
                    (
                        Item.U4((uint)dv.VarID),
                        Item.A(dv.Name),
                        Item.A(dv.Unit)
                    ));
            }
            return Item.L(items);
        }

        private Item GetCEInfo()
        {
            var events = GlobalData.EAPEvents.Where(m => m.Enable).ToList();
            
            List<Item> items = new List<Item>();
            List<Item> idItems = new List<Item>();
            foreach (var ev in events)
            {
                var vids = new List<VariableInfo>();
                if(ev.Reports!=null)
                {
                    ev.Reports!.ForEach(m =>
                    {
                        vids.AddRange(m.Variables!);
                    });
                    var ids = vids.Select(m => m.VarID).Distinct().ToList();
                  
                    ids.ForEach(m =>
                    {
                        idItems.add(Item.A(m.toString()));
                    });
                }
                
                items.Add(Item.L
                    (
                        Item.U4((uint)ev.CEID),
                        Item.A(ev.Name),
                        Item.L(idItems)
                    ));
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
                    ControlState = eControlState.ONLINEREMOTE;
                    Commons.EAPRemote = true;
                    break;
                case ConnectionState.Connected:
                    ControlState = eControlState.ONLINELOCAL;
                    break;
                default:
                    ControlState = eControlState.OFFLINE;
                    Commons.EAPRemote = false;
                    break;

            }

        }
    }

}
