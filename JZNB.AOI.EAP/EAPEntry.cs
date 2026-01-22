
using Azure;
using Azure.Core;
using CommunityToolkit.Mvvm.Messaging;
using Dm;
using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Job;
using JZNB.AOI.Model.DbModel.Job.EAP;
using log4net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OpenCvSharp;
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


        #region Func
        public Func<PrimaryMessageWrapper, Item>? S3F27_ChangeAccessFunc;

        public Func<PrimaryMessageWrapper, Item>? S2F13_GetSelectedECItemFunc;

        public Func<PrimaryMessageWrapper, Item>? S1F13_GetSelectedSVItemFunc;

        public Func<PrimaryMessageWrapper, Item>? S16F15_PRJobMultiCreateFunc;

        public Func<PrimaryMessageWrapper, Item>? S14F9_ControlJobCreateFunc;


        public Func<Item>? S1F11_GetSVNameListFunc;

        public Func<Item>? S2F29_GetECNameListFunc;

        public Func<Item>? S1F21_GetDVNameListFunc;

        public Func<Item>? S1F23_GetCENameListFunc;

        public Func<Item>? S2F57_GetEnableEventFunc;

        public Func<PrimaryMessageWrapper, eERACK>? S2F37_EnableDisableEventFunc;

        public Func<PrimaryMessageWrapper, eLRACK>? S2F35_LinkReportFunc;

        public Func<PrimaryMessageWrapper, eDRACK>? S2F33_DefineReportFunc;

        public Func<PrimaryMessageWrapper, Item>? S3F17_CarrierAction;



        public Func<PrimaryMessageWrapper, bool>? S2F31_SetDateTimeFunc;

        public Action<PrimaryMessageWrapper>? S2F41_HostCommandSendAction;

        #endregion

        #region Singleton
        private static EAPEntry? instance;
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

        #endregion


        #region FieldAndProperty

        public string ModuleName { get; set; } = "EAP";

        public ManualResetEvent ManualEvent = new ManualResetEvent(true);

        private uint DATAID { get; set; } = 0;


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


        #endregion


        #region StartEAP

        /// <summary>
        /// 启动连接
        /// </summary>
        /// <returns></returns>
        public async Task StartAsync()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            secsGem?.Dispose();

            if (connector is not null)
            {
                await connector.DisposeAsync();
            }

            var options = Options.Create(new SecsGemOptions
            {
                IsActive = false,
                IpAddress = GlobalData.EAPConfig.HostIP,
                Port = GlobalData.EAPConfig.HostPort,
                SocketReceiveBufferSize = 65535,
                DeviceId = (ushort)GlobalData.EAPConfig.DeviceID,
                LinkTestInterval = 5000,

            });

            connector = new HsmsConnection(options, logger);
            connector.LinkTestEnabled = true;
            connector.ConnectionChanged += Connector_ConnectionChanged;
            secsGem = new SecsGem(options, connector, logger);
            connector.Start(CTS.Token);
            await StartHandleMessageAsync();
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
        }

        public async void StopAsync()
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            if (secsGem != null)
            {
                secsGem.Dispose();
            }
            secsGem = null;
            if (connector is not null)
            {
                await connector.DisposeAsync();
            }
            connector = null;
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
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
                    ControlState = eControlState.REMOTE;
                    Commons.EAPRemote = true;
                    break;
                case ConnectionState.Connected:
                    ControlState = eControlState.LOCAL;
                    break;
                default:
                    ControlState = eControlState.OFFLINE;
                    Commons.EAPRemote = false;
                    break;

            }

        }

        #endregion

        #region MessageProcessEntry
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
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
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
                    case 14:
                        await HandleStream14MessageAsync(wrapper);
                        break;
                    case 16:
                        await HandleStream16MessageAsync(wrapper);
                        break;
                    default:
                        break;
                }
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        private async Task HandleStream14MessageAsync(PrimaryMessageWrapper wrapper)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
                byte S = wrapper.PrimaryMessage.S;
                byte F = wrapper.PrimaryMessage.F;

                var response = new SecsMessage(S, (byte)(F + 1), false);
                switch (F)
                {

                    case 9:
                        //PRJobMultiCreate                      
                        response.SecsItem = S14F9_ControlJobCreateFunc?.Invoke(wrapper);
                        break;

                    default:
                        break;
                }
                await wrapper.TryReplyAsync(response, CTS.Token);

                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        private async Task HandleStream16MessageAsync(PrimaryMessageWrapper wrapper)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
                byte S = wrapper.PrimaryMessage.S;
                byte F = wrapper.PrimaryMessage.F;

                var response = new SecsMessage(S, (byte)(F + 1), false);
                switch (F)
                {

                    case 15:
                        //PRJobMultiCreate                      
                        response.SecsItem = S16F15_PRJobMultiCreateFunc?.Invoke(wrapper);
                        break;

                    default:
                        break;
                }
                await wrapper.TryReplyAsync(response, CTS.Token);

                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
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
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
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
                        response.SecsItem = S1F13_GetSelectedSVItemFunc?.Invoke(wrapper);
                        break;
                    case 11:
                        //Status Variable Namelist Request
                        response.SecsItem = S1F11_GetSVNameListFunc?.Invoke();
                        break;
                    case 15:
                        //Request OFF-LINE
                        ControlState = eControlState.OFFLINE;
                        break;
                    case 17:
                        //Request ON-LINE
                        ControlState = eControlState.REMOTE;
                        break;
                    case 21:
                        //Data Variable Namelist Request
                        response.SecsItem = S1F21_GetDVNameListFunc?.Invoke();
                        break;
                    case 23:
                        //Collection Event Namelist Request
                        response.SecsItem = S1F23_GetCENameListFunc?.Invoke();
                        break;
                    default:
                        break;
                }
                await wrapper.TryReplyAsync(response, CTS.Token);

                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }

        }

        /// <summary>
        /// 处理Steam2消息
        /// </summary>
        /// <param name="wrapper"></param>
        /// <returns></returns>
        private async Task HandleStream2MessageAsync(PrimaryMessageWrapper wrapper)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
                byte S = wrapper.PrimaryMessage.S;
                byte F = wrapper.PrimaryMessage.F;

                var response = new SecsMessage(S, (byte)(F + 1), false);
                switch (F)
                {
                    case 13:
                        //Equipment Constant Request
                        response.SecsItem = S2F13_GetSelectedECItemFunc?.Invoke(wrapper);
                        break;
                    case 17:
                        //Date and Time Request
                        response.SecsItem = Item.A(DateTime.Now.ToString("yyyyMMddHHmmss"));
                        break;
                    case 29:
                        //Equipment Constant Namelist Request
                        response.SecsItem = S2F29_GetECNameListFunc?.Invoke();
                        break;
                    case 31:
                        //Date and Time Set Request
                        var result = S2F31_SetDateTimeFunc!.Invoke(wrapper);
                        byte by = (byte)(result ? 0 : 1);
                        response.SecsItem = Item.B(by);
                        break;
                    case 33:
                        //Define Report
                        var DRACK = S2F33_DefineReportFunc!.Invoke(wrapper);
                        response.SecsItem = Item.B((byte)DRACK);
                        break;
                    case 35:
                        //Link Event Report
                        var LRACK = S2F35_LinkReportFunc!.Invoke(wrapper);
                        response.SecsItem = Item.B((byte)LRACK);
                        break;
                    case 37:
                        //Enable/Disable Event Report
                        var ERACK = S2F37_EnableDisableEventFunc!.Invoke(wrapper);
                        response.SecsItem = Item.B((byte)ERACK);
                        break;
                    case 41:
                        //Host Command Send
                        //相当于深拷贝一个Item
                        var message = wrapper.PrimaryMessage.ToSml().ToSecsMessage();
                        response.SecsItem = message.SecsItem;
                        response.SecsItem!.Items[0] = Item.B(0);
                        S2F41_HostCommandSendAction?.Invoke(wrapper);
                        break;
                    case 57:
                        response.SecsItem = S2F57_GetEnableEventFunc?.Invoke();
                        break;
                    default:
                        break;
                }

                await wrapper.TryReplyAsync(response, CTS.Token);
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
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
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
                byte S = wrapper.PrimaryMessage.S;
                byte F = wrapper.PrimaryMessage.F;

                var response = new SecsMessage(S, (byte)(F + 1), false);
                switch (F)
                {
                    case 17:
                        response.SecsItem = S3F17_CarrierAction?.Invoke(wrapper);
                        break;
                    case 27:
                        //Change Access                        
                        response.SecsItem = S3F27_ChangeAccessFunc!.Invoke(wrapper);
                        break;
                    default:
                        break;
                }
                await wrapper.TryReplyAsync(response, CTS.Token);
                str = Utils.TryFindResource("EndStr", "End");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
        }

        #endregion



        public void ReportAlarm(AlarmType alarm)
        {
            if (secsGem == null)
            {
                return;
            }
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



        /// <summary>
        /// 获取指定vid的值
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        public Item? GetValueByVID(uint id)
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

        public void ReportEvent(eEventName eventName)
        {
            try
            {
                ManualEvent.WaitOne();
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{eventName.toString()}", ModuleName);
                if (secsGem == null)
                {
                    return;
                }
                var eventInfo = GlobalData.EAPEvents.FirstOrDefault(m => m.Name == eventName.toString());
                if (eventInfo == null)
                {
                    LogService.Instance.Error($"Can not find event:{eventName.toString()}", ModuleName);
                    return;
                }
                if (!eventInfo.Enable)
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
                        vidValueItems!.add(GetValueByVID(vid.VarID));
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
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
            finally
            {
                ManualEvent.Set();
            }

        }

    }

}
