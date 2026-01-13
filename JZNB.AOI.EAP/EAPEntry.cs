
using Azure;
using Azure.Core;
using CommunityToolkit.Mvvm.Messaging;
using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Job;
using JZNB.AOI.Model.DbModel.Job.EAP;
using log4net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using PooledAwait;
using Secs4Net;
using Secs4Net.Json;
using Secs4Net.Sml;
using SqlSugar;
using SqlSugar.Extensions;
using System.CodeDom;
using System.Data;
using System.Formats.Tar;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata.Ecma335;
using System.Text;
using System.Text.Json.Nodes;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using ConnectionState = Secs4Net.ConnectionState;
using EventInfo = JZNB.AOI.Model.DbModel.Job.EAP.EventInfo;

namespace JZNB.AOI.EAP
{

    public class EAPEntry
    {
        public Func<PrimaryMessageWrapper, Item>? ChangeAccessFunc;

        public Func<PrimaryMessageWrapper, eERACK>? EnableDisableEventFunc;

        public Func<PrimaryMessageWrapper, eLRACK>? LinkReportFunc;

        public Func<PrimaryMessageWrapper, eDRACK>? DefineReportFunc;

        /// <summary>
        /// 模块名称，打印log用
        /// </summary>
        public string ModuleName { get; set; } = "EAP";

        public ILog SECSLog = LogManager.GetLogger("SECS");
        public ILog EAPLog = LogManager.GetLogger("EAP");

        private static EAPEntry? instance;
        private EAPEntry() { }

        private static object locker = new object();

        public uint DATAID { get; set; } = 0;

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
                            log4net.Config.XmlConfigurator.ConfigureAndWatch(new FileInfo("log4net.config"));
                        }
                    }
                }
                return instance;

            }
        }

        /// <summary>
        /// SecsGem实例
        /// </summary>
        private SecsGem? secsGem;




        /// <summary>
        /// HSMS连接实例
        /// </summary>
        private HsmsConnection? connector;

        /// <summary>
        /// SecsGEM log实例
        /// </summary>
        private readonly ISecsGemLogger logger = new SecsLogger();


        /// <summary>
        /// 取消句柄源
        /// </summary>
        private CancellationTokenSource CTS = new();


        private eControlState _ControlState;


        /// <summary>
        /// 控制状态，准备通过状态来控制命令的执行
        /// </summary>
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

        /// <summary>
        /// 启动连接
        /// </summary>
        /// <returns></returns>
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
            await StartHandleMessageAsync();

        }


        /// <summary>
        /// 启动处理secs消息的任务
        /// </summary>
        /// <returns></returns>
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

        /// <summary>
        /// 处理消息方法
        /// </summary>
        /// <param name="wrapper"></param>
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

        /// <summary>
        /// 处理Stream3消息
        /// </summary>
        /// <param name="wrapper"></param>
        /// <returns></returns>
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
                    case 27:
                        //Change Access                        
                        response.SecsItem = ChangeAccess(wrapper);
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

        /// <summary>
        /// 修改EFEM模式
        /// </summary>
        /// <param name="wrapper"></param>
        /// <returns></returns>
        private Item ChangeAccess(PrimaryMessageWrapper wrapper)
        {
            return ChangeAccessFunc!.Invoke(wrapper);           
        }

        public void ReportAlarm(AlarmType alarm)
        {
            var text = alarm.ToString();
            var alarmItem = Item.L(
               Item.B(1),
                Item.U4((uint)(alarm)),
                Item.A(text)
            );

            var message = new SecsMessage(5, 1, true)
            {
                Name = "ALARMREPORT",
                SecsItem = alarmItem
            };
            var response = secsGem!.SendAsync(message);
        }

        #region ReportEvent
        public void ReportCommonEvent(eEventName eventName)
        {
            var eventInfo = GlobalData.EAPEvents.FirstOrDefault(m => m.Name == eventName.toString());
            if(eventInfo==null)
            {
                LogService.Instance.Error($"Can not find event:{eventName.toString()}",ModuleName);
                return;
            }
            if(!eventInfo.Enable)
            {
                LogService.Instance.Error($"This event is not enabled:{eventName.toString()}", ModuleName);
                return;
            }
            var dataID = DATAID + 1;
            var ceid = eventInfo.CEID;


            var reportIDs = GlobalData.EAPEventReport.Where(m => m.EventID == ceid).Select(m => m.ReportID).ToList();
            List<Item> reportItems = new List<Item>();
            reportIDs.ForEach(rptID =>
            {
                var vids = GlobalData.EAPVariables.Where(m => m.ReportID == rptID).ToList();
                List<Item> vidValueItems = new List<Item>();
                vids.ForEach(vid =>
                {
                    vidValueItems!.add(GetVID(vid.VarID));
                });
                var item = Item.L(
                        Item.U4(rptID),
                        Item.L(vidValueItems)
                        ); 
                reportItems.Add(item);
            });
            var responsItem = Item.L(
                Item.U4(dataID),
                Item.U4(ceid),
                Item.L(reportItems)

                );
            var message = new SecsMessage(6, 11, true)
            {
                Name = "EVENTREPORT",
                SecsItem = responsItem
            };
            var response = secsGem!.SendAsync(message);
        }
        #endregion




        /// <summary>
        /// 处理Steam2消息
        /// </summary>
        /// <param name="wrapper"></param>
        /// <returns></returns>
        private async Task HandleStream2MessageAsync(PrimaryMessageWrapper wrapper)
        {
            try
            {
                byte S = wrapper.PrimaryMessage.S;
                byte F = wrapper.PrimaryMessage.F;

                var response = new SecsMessage(S, (byte)(F + 1), false);
                switch (F)
                {
                    case 13:
                        //Equipment Constant Request
                        response.SecsItem = GetSelectedECItem(wrapper);
                        break;
                    case 17:
                        //Date and Time Request
                        response.SecsItem = Item.A(DateTime.Now.ToString("yyyyMMddHHmmss"));
                        break;
                    case 29:
                        //Equipment Constant Namelist Request
                        response.SecsItem = GetECNameList();
                        break;
                    case 31:
                        //Date and Time Set Request
                        var result = SetDateTime(wrapper);
                        byte by = (byte)(result ? 0 : 1);
                        response.SecsItem = Item.B(by);
                        break;
                    case 33:
                        //Define Report
                        var DRACK = DefineReport(wrapper);
                        response.SecsItem = Item.B((byte)DRACK);
                        break;
                    case 35:
                        //Link Event Report
                        var LRACK = LinkReport(wrapper);
                        response.SecsItem = Item.B((byte)LRACK);
                        break;
                    case 37:
                        //Enable/Disable Event Report
                        var ERACK = EnableDisableEvent(wrapper);
                        response.SecsItem = Item.B((byte)ERACK);
                        break;
                    case 41:
                        //Host Command Send
                        //相当于深拷贝一个Item
                        var message = wrapper.PrimaryMessage.ToSml().ToSecsMessage();
                        response.SecsItem = message.SecsItem;
                        response.SecsItem!.Items[0] = Item.B(0);
                        HostCommandSend(wrapper);
                        break;
                    case 57:
                        response.SecsItem = GetEnableEvent();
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

        /// <summary>
        /// 获取使能的Event
        /// </summary>
        /// <returns></returns>
        private Item GetEnableEvent()
        {
            var evs = GlobalData.EAPEvents.Where(m => m.Enable == true).ToList();
            List<Item> items = new List<Item>();
            foreach (var ev in evs)
            {
                items.Add(Item.U4(ev.CEID));
            }
            return Item.L(items);
        }

        private eERACK EnableDisableEvent(PrimaryMessageWrapper wrapper)
        {
           return EnableDisableEventFunc!.Invoke(wrapper);
        }

        private eLRACK LinkReport(PrimaryMessageWrapper wrapper)
        {
            return  LinkReportFunc!.Invoke(wrapper);
        }

        private eDRACK DefineReport(PrimaryMessageWrapper wrapper)
        {
           
            return DefineReportFunc!.Invoke(wrapper);
        }


        /// <summary>
        /// 处理Stream1消息
        /// </summary>
        /// <param name="wrapper"></param>
        /// <returns></returns>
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
                        response.SecsItem = GetSelectedSVItem(wrapper);
                        break;
                    case 11:
                        //Status Variable Namelist Request
                        response.SecsItem = GetSVNameList();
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
                        response.SecsItem = GetDVNameList();
                        break;
                    case 23:
                        //Collection Event Namelist Request
                        response.SecsItem = GetCENameList();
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

        private bool SetDateTime(PrimaryMessageWrapper wrapper)
        {

            string dateStr = wrapper.PrimaryMessage.SecsItem!.GetString();
            bool result = Utils.SetLocalTimeByStr(dateStr);
            if (!result)
            {
                LogService.Instance.Error("Set Date Time Failed", ModuleName);
                return false;
            }
            return true;

        }

        /// <summary>
        /// S3F17消息的处理
        /// </summary>
        /// <param name="wrapper"></param>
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

        /// <summary>
        /// 从消息中解析出SlotMaps
        /// </summary>
        /// <param name="wrapper"></param>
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

        /// <summary>
        /// 处理S2F41消息
        /// </summary>
        /// <param name="wrapper"></param>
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

        /// <summary>
        /// 获取指定的EC的值
        /// </summary>
        /// <param name="wrapper"></param>
        /// <returns></returns>
        private Item GetSelectedECItem(PrimaryMessageWrapper wrapper)
        {
            var ids = wrapper.PrimaryMessage.SecsItem!.Items.Select(m => m.FirstValue<UInt32>()).ToList();
            List<Item> items = new List<Item>();
            for (int i = 0; i < ids.Count; i++)
            {
                var tmp = GetVID(ids[i]);
                if (tmp == null)
                {
                    LogService.Instance.Warn("Can not find ID:", ids[i].ToString());
                    continue;
                }
                items.Add(tmp);
            }
            return Item.L(items);
        }

        /// <summary>
        /// 获取指定的SV的值
        /// </summary>
        /// <param name="wrapper"></param>
        /// <returns></returns>
        private Item GetSelectedSVItem(PrimaryMessageWrapper wrapper)
        {
            var ids = wrapper.PrimaryMessage.SecsItem!.Items.Select(m => m.FirstValue<UInt32>()).ToList();
            List<Item> items = new List<Item>();
            for (int i = 0; i < ids.Count; i++)
            {
                var tmp = GetVID(ids[i]);
                if (tmp == null)
                {
                    LogService.Instance.Warn("Can not find ID:", ids[i].ToString());
                    continue;
                }
                items.Add(tmp);
            }
            return Item.L(items);
        }

        /// <summary>
        /// 获得所有的SV
        /// </summary>
        /// <returns></returns>
        private Item GetSVNameList()
        {
            var svs = GlobalData.EAPVariables.Where(m => m.Type == eVariableType.SV.ToString()).ToList();
            List<Item> items = new List<Item>();
            foreach (var sv in svs)
            {
                items.Add(Item.L
                    (
                        Item.U4(sv.VarID),
                        Item.A(sv.Name),
                        Item.A(sv.Unit)
                    ));
            }
            return Item.L(items);
        }

        /// <summary>
        /// 获取所有EC
        /// </summary>
        /// <returns></returns>
        private Item GetECNameList()
        {
            var ecs = GlobalData.EAPVariables.Where(m => m.Type == eVariableType.EC.ToString()).ToList();
            List<Item> items = new List<Item>();
            foreach (var ec in ecs)
            {
                items.Add(Item.L
                    (
                        Item.U4((uint)ec.VarID),
                        Item.A(ec.Name),
                        Item.A(ec.MinValue),
                        Item.A(ec.MaxValue),
                        Item.A(ec.DefValue),
                        Item.A(ec.Unit)
                    ));
            }
            return Item.L(items);
        }


        /// <summary>
        /// 获取所有DV
        /// </summary>
        /// <returns></returns>
        private Item GetDVNameList()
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

        /// <summary>
        /// 获取所有的EVENT
        /// </summary>
        /// <returns></returns>
        private Item GetCENameList()
        {
            var events = GlobalData.EAPEvents.Where(m => m.Enable).ToList();

            List<Item> items = new List<Item>();
            List<Item> idItems = new List<Item>();
            foreach (var ev in events)
            {
                var vids = new List<VariableInfo>();
                if (ev.Reports != null)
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

        /// <summary>
        /// 获取指定vid的值
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        private Item? GetVID(uint id)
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

        /// <summary>
        /// 连接状态回调
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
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
