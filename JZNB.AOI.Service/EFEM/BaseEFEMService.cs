using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.EAP;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.EAP;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Logging;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration.Internal;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media.Animation;

namespace JZNB.AOI.Service.EFEM
{
    public abstract class BaseEFEMService
    {
        public Task LP1Task { get; set; } = Task.CompletedTask;
        public Task LP2Task { get; set; } = Task.CompletedTask;

        /// <summary>
        /// 连接状态改变委托
        /// </summary>
        public Action? ConnectionChangedAction { get; set; }

        /// <summary>
        /// 模块名称仅为log用
        /// </summary>
        public string ModuleName { get; set; } = "EFEM";

        /// <summary>
        /// 连接用Socket
        /// </summary>
        protected SocketClientHelper? Client { get; set; }

        /// <summary>
        /// 标志位
        /// </summary>
        public EFEMFlag Flag { get; set; } = new EFEMFlag();

        /// <summary>
        /// LP1的临时Mapping
        /// </summary>
        public string LP1Mapping { get; set; } = "";

        /// <summary>
        /// LP2的临时Mapping
        /// </summary>
        public string LP2Mapping { get; set; } = "";

        /// <summary>
        /// LP1的临时CarrierID
        /// </summary>
        public string LP1CarrierID { get; set; } = "";

        /// <summary>
        /// LP2的临时CarrierID
        /// </summary>
        public string LP2CarrierID { get; set; } = "";

        /// <summary>
        /// 取消令牌源
        /// </summary>
        CancellationTokenSource cts = new CancellationTokenSource();

        /// <summary>
        /// 消息集合
        /// </summary>
        BlockingCollection<string> MessageList = new BlockingCollection<string>();

        protected EAPService eap;
        public BaseEFEMService(EAPService eap)
        {
            this.eap = eap;
            eap.EFEM = this;
        }

        /// <summary>
        /// 连接状态
        /// </summary>
        public bool IsConnected
        {
            get
            {
                if (!GlobalData.CommonConfig.EFEMEnable)
                {
                    return true;
                }
                if (Client == null)
                {
                    return false;
                }
                return Client.IsConnected;
            }
        }

        /// <summary>
        /// 检查标志位的值
        /// </summary>
        /// <param name="propName">属性名称</param>
        /// <param name="timeout">超时</param>
        /// <returns></returns>
        protected bool CheckProperty(string propName, int timeout)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            return Task.Run(() =>
            {
                DateTime start = DateTime.Now;
                while (true)
                {
                    PropertyInfo flagProp = GetType().GetProperty(nameof(Flag))!;
                    EFEMFlag flagValue = (EFEMFlag)flagProp.GetValue(this)!;

                    PropertyInfo pi = flagValue.GetType().GetProperty(propName)!;
                    bool value = (bool)pi.GetValue(flagValue)!;
                    if (value)
                    {
                        return true;
                    }
                    TimeSpan ts = DateTime.Now - start;
                    if (ts.TotalMilliseconds > timeout)
                    {
                        return false;
                    }
                    Task.Delay(100).Wait();
                }
            }).Result;

        }

        /// <summary>
        /// 连接
        /// </summary>
        /// <param name="ip">ip</param>
        /// <param name="port">端口</param>
        public void Connect(string ip, int port)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return;
            }

            Client = new SocketClientHelper(ip, port);
            Client.HandleClientClose = new Action<SocketClientHelper>(HandleClientClose);
            Client.HandleClientConnected = new Action<SocketClientHelper>(HandleClientConnected);
            Client.HandleReceiveMessage = new Action<byte[], SocketClientHelper>(HandleReceiveMessage);
            Client.Connect();
            Task.Run(() =>
            {
                while (true)
                {
                    if (cts.IsCancellationRequested)
                    {
                        break;
                    }
                    foreach (var message in MessageList.GetConsumingEnumerable())
                    {
                        try
                        {
                            HandleMessage(message);
                            Thread.Sleep(100);
                        }
                        catch (Exception ex)
                        {
                            LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                        }
                    }
                }

            }, cts.Token);

        }

        /// <summary>
        /// 处理接收到的信息
        /// </summary>
        /// <param name="data">接收到的字节</param>
        /// <param name="helper">Socket</param>
        private void HandleReceiveMessage(byte[] data, SocketClientHelper helper)
        {
            try
            {
                string message = Encoding.ASCII.GetString(data);
                var str = Utils.TryFindResource("ReceiveStr", "RECV");
                LogService.Instance.Info($"{str}:{message.Trim()}", ModuleName);

                str = Utils.TryFindResource("ADDUpperStr", "ADD");
                var messages = message.Split(new char[] { '\r', '\n', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).ToList();
                foreach (var msg in messages)
                {
                    LogService.Instance.Info($"{str}:{msg}", ModuleName);
                    MessageList.Add(msg);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }

        }

        /// <summary>
        /// 连接上EFEM的回调
        /// </summary>
        /// <param name="helper"></param>
        private void HandleClientConnected(SocketClientHelper helper)
        {
            var str = Utils.TryFindResource("EFEMConnectedStr", "EFEM connected");
            LogService.Instance.Info("{str}", ModuleName);
            ConnectionChangedAction?.Invoke();
        }

        /// <summary>
        /// 关闭Socket的回调
        /// </summary>
        /// <param name="helper"></param>
        private void HandleClientClose(SocketClientHelper helper)
        {
            var str = Utils.TryFindResource("EFEMDisConnectedStr", "EFEM disconnected");
            LogService.Instance.Info("{str}", ModuleName);
            ConnectionChangedAction?.Invoke();
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        public void Disconnect()
        {
            if (Client != null && Client.IsConnected)
            {
                Client.Close();
            }
        }

        #region VirtualPart
        /// <summary>
        /// 获取从Aligner取料的命令
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <returns></returns>
        protected virtual string GetPickFromAlignerCommand(eARM arm)
        {
            return $"MOV:LOAD/ROB1/ALIGN1/{arm};\r";
        }

        /// <summary>
        /// 获取从翻转台取料的命令
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <returns></returns>
        protected virtual string GetPickFromFlipperCommand(eARM arm)
        {
            return $"MOV:LOAD/ROB1/TRN/{arm};\r";
        }

        /// <summary>
        /// 获取从LoadPort取料的命令
        /// </summary>
        /// <param name="arm">手表</param>
        /// <param name="loadPort">LoadPort</param>
        /// <param name="slot">槽位号</param>
        /// <returns></returns>
        protected virtual string GetPickFromLoadPortCommand(eARM arm, eLoadPort loadPort, string slot)
        {
            return $"MOV:LOAD/ROB1/{loadPort.ToString().Trim('L')}{slot.PadLeft(2, '0')}/{arm};\r";
        }

        /// <summary>
        /// 获取从Stage取料的命令
        /// </summary>
        /// <param name="arm"></param>
        /// <returns></returns>
        protected virtual string GetPickFromStageCommand(eARM arm)
        {
            return $"MOV:LOAD/ROB1/LL1/{arm};\r";
        }

        /// <summary>
        /// 获取放料到Aligner命令
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <returns></returns>
        protected virtual string GetPlaceToAlignerCommand(eARM arm)
        {
            return $"MOV:UNLOAD/ROB1/ALIGN1/{arm};\r";
        }

        /// <summary>
        /// 获取放料到翻转台命令
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <returns></returns>
        protected virtual string GetPlaceToFlipperCommand(eARM arm)
        {
            return $"MOV:UNLOAD/ROB1/TRN1/{arm};\r";
        }

        /// <summary>
        /// 获取放料到LoadPort命令
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="loadPort">LoadPort</param>
        /// <param name="slot">槽位</param>
        /// <returns></returns>
        protected virtual string GetPlaceToLoadPortCommand(eARM arm, eLoadPort loadPort, string slot)
        {
            return $"MOV:UNLOAD/ROB1/{loadPort.ToString().Trim('L')}{slot.PadLeft(2, '0')}/{arm};\r";
        }

        /// <summary>
        /// 获取放料到Stage命令
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <returns></returns>
        protected virtual string GetPlaceToStageCommand(eARM arm)
        {
            return $"MOV:UNLOAD/ROB1/LL1/{arm};\r";
        }

        /// <summary>
        /// 获取Mapping命令
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        protected virtual string GetMappingCommand(eLoadPort loadPort)
        {
            return $"GET:MAPDT/{loadPort.ToString().Trim('L')};\r";
        }

        /// <summary>
        /// 获取上锁命令
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <returns></returns>
        protected virtual string GetLockCommand(eLoadPort loadPort)
        {
            return $"MOV:LOCK/{loadPort.ToString().Trim('L')};\r";
        }

        /// <summary>
        /// 获取松开命令
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        protected virtual string GetUnlockCommand(eLoadPort loadPort)
        {
            return $"MOV:UNLOCK/{loadPort.ToString().Trim('L')};\r";
        }

        /// <summary>
        /// 获取Dock命令
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        protected virtual string GetDockCommand(eLoadPort loadPort)
        {
            return $"MOV:DOCK/{loadPort.ToString().Trim('L')};\r";
        }

        /// <summary>
        /// 获取Undock命令
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <returns></returns>
        protected virtual string GetUndockCommand(eLoadPort loadPort)
        {
            return $"MOV:UNDOCK/{loadPort.ToString().Trim('L')};\r";
        }

        /// <summary>
        /// 获取打开LoadPort命令
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <returns></returns>
        protected virtual string GetOpenLoadPortCommand(eLoadPort loadPort)
        {
            return $"MOV:OPEN/{loadPort.ToString().Trim('L')};\r";
        }

        /// <summary>
        /// 获取关闭LoadPort命令
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        protected virtual string GetCloseLoadPortCommand(eLoadPort loadPort)
        {
            return $"MOV:CLOSE/{loadPort.ToString().Trim('L')};\r";
        }

        /// <summary>
        /// 获取初始化所有命令
        /// </summary>
        /// <returns></returns>
        protected virtual string GetHomeAllCommand()
        {
            return $"MOV:INIT/ALL;\r";
        }

        /// <summary>
        /// 获取有料状态查询命令
        /// </summary>
        /// <returns></returns>
        protected virtual string GetTrackStateCommand()
        {
            return $"GET:STATE/TRACK;\r";
        }


        /// <summary>
        /// 主动获取有无Foup查询命令
        /// </summary>
        /// <returns></returns>
        protected virtual string GetFoupStateCommand(eLoadPort loadPort)
        {
            return "";
        }

        /// <summary>
        /// 获取CarrierID命令
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <returns></returns>
        protected virtual string GetCarrierIDCommand(eLoadPort loadPort)
        {
            return $"GET:CSTID/{loadPort.ToString().Trim('L')};\r";
        }

        /// <summary>
        /// 获取寻边指令（为了兼容FCD，添加角度参数）
        /// </summary>
        /// <param name="angle">角度</param>
        /// <returns></returns>
        protected virtual string GetAlignCommand(double angle = 0)
        {
            return $"MOV:ALIGN/ALIGN1;\r";
        }

        /// <summary>
        /// 获取设置Align角度命令
        /// </summary>
        /// <param name="angle"></param>
        /// <returns></returns>
        protected virtual string GetSetAlignAngleCommand(double angle)
        {
            return $"SET:ALIGN/ALIGN1/D{angle.ToString("F2")};\r";
        }

        /// <summary>
        /// 获取清除错误指令
        /// </summary>
        /// <returns></returns>
        protected virtual string GetClearErrorCommand()
        {
            return $"SET:ERROR/CLEAR;\r";
        }

        /// <summary>
        /// 获取设置模式指令
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <param name="mode">模式</param>
        /// <returns></returns>
        protected virtual string GetSetModeCommand(eLoadPort loadPort, eEFEMMode mode)
        {
            return $"SET:MODE/{loadPort.ToString().Trim('L')}/{mode.ToString()};\r";
        }

        /// <summary>
        /// 获取模式指令
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <param name="mode">模式</param>
        /// <returns></returns>
        protected virtual string GetModeCommand(eLoadPort loadPort, eEFEMMode mode)
        {
            return $"GET:MODE/{loadPort.ToString().Trim('L')}/{mode.ToString()};\r";
        }

        /// <summary>
        /// 获取设置塔灯的命令
        /// </summary>
        /// <param name="ledType">灯</param>
        /// <param name="state">状态</param>
        /// <returns></returns>
        protected virtual string GetSetTowerLedCommand(eTowerLed ledType, eLedState state)
        {
            return $"SET:SIGOUT/STOWER/{ledType}/{state};\r";
        }

        /// <summary>
        /// 获取设置蜂鸣器命令
        /// </summary>
        /// <param name="state">状态</param>
        /// <returns></returns>
        protected virtual string GetSetBuzzerCommand(eBuzzerState state)
        {
            return $"SET:SIGOUT/STOWER/BUZZER1/{state};\r";
        }

        /// <summary>
        /// 走到Stage等待位
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <returns></returns>
        protected virtual string GetGoToStageCommand(eARM arm)
        {
            return $"MOV:GOTO/ROB1/LL1/{arm}";
        }




        /// <summary>
        /// 设置寻边角度
        /// </summary>
        /// <param name="angle"></param>
        /// <returns></returns>
        public virtual bool SetAlignAngle(double angle)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsSetAlignAngle = false;
                string cmd = GetSetAlignAngleCommand(angle);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckProperty(nameof(Flag.IsSetAlignAngle), GlobalData.EFEM.NoMoveTimeout))
                {
                    return false;
                }
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 从消息中解析出Mapping信息
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <param name="message">消息</param>
        /// <param name="mapping"></param>
        /// <returns></returns>
        protected virtual bool GetMappingFromMessage(eLoadPort loadPort, string message, out string mapping)
        {

            mapping = "";
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                string find = "MAPDT/" + loadPort.ToString().Trim('L') + "/";
                int index = message.IndexOf(find);
                if (index < 0)
                {
                    str = Utils.TryFindResource("MappingFormatErrorStr", "Mapping format is not correct");
                    LogService.Instance.Error("{str}", ModuleName);
                }
                mapping = message.Substring(index + find.Length, 25);
                var tmp = Utils.TryFindResource("EndStr", "end");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {tmp}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
            return false;

        }

        /// <summary>
        /// 从消息中获取在料信息
        /// </summary>
        /// <param name="message">消息</param>
        /// <param name="arm1Present">ARM1上有料</param>
        /// <param name="arm2Present">ARM2上有料</param>
        /// <param name="alignPresent">Aligner上有料</param>
        /// <returns></returns>
        protected virtual bool GetPresentState(string message, out bool arm1Present, out bool arm2Present, out bool alignPresent)
        {

            arm1Present = true;
            arm2Present = true;
            alignPresent = true;
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                string find = "INF:STATE/TRACK/";
                str = message.Substring(message.LastIndexOf(find) + find.Length).Trim().Trim(';');
                string part1 = str.Substring(0, 4);
                string part2 = str.Substring(4, 4);
                string part3 = str.Substring(8, 4);

                arm1Present = part1 == "NONE" ? false : true;
                arm2Present = part2 == "NONE" ? false : true;
                alignPresent = part3 == "NONE" ? false : true;
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }
            return false;

        }

        /// <summary>
        /// 处理单个消息
        /// </summary>
        /// <param name="message"></param>
        protected virtual void HandleMessage(string message)
        {
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}-{message} {str}", ModuleName);
                var isStr = Utils.TryFindResource("IsStr", "is");
                if (message.StartsWith("ABS:"))
                {
                    str = Utils.TryFindResource("ABSMessageReceivedStr", "ABS Message Received");
                    LogService.Instance.Warn($"{str}", ModuleName);
                    GlobalData.EmergencyStop = true;
                    LogService.Instance.Warn($"GlobalData.EmergencyStop is {GlobalData.EmergencyStop}");
                }
                else if (message.StartsWith("INF:READY/COMM"))
                {
                    str = message.Replace("INF", "ACK");
                    SendCommand(str + ";\r");
                    Flag.IsAckReady = true;
                    LogService.Instance.Debug($" Flag.IsAckReady {isStr} {Flag.IsAckReady}", ModuleName);
                }
                else if (message.StartsWith("INF:INIT/ALL"))
                {
                    Flag.IsHomeAll = true;
                    LogService.Instance.Debug($"Flag.IsHomeAll {isStr} {Flag.IsHomeAll}", ModuleName);
                }
                else if (message.StartsWith("INF:ALIGN"))
                {
                    SendCommand(message.Replace("INF", "ACK"));
                    Flag.IsAlign = true;
                    LogService.Instance.Debug($"Flag.IsAlign {isStr} {Flag.IsAlign}", ModuleName);
                }
                else if (message.StartsWith("ACK:ALIGN/ALIGN1/D"))
                {
                    Flag.IsSetAlignAngle = true;
                    LogService.Instance.Debug($"Flag.IsSetAlignAngle {isStr} {Flag.IsSetAlignAngle}", ModuleName);
                }
                else if (message.StartsWith("ACK:SIGOUT/STOWER"))
                {
                    if (message.Contains("BUZZER"))
                    {
                        Flag.IsSetBuzzer = true;
                        LogService.Instance.Debug($"Flag.IsSetBuzzer {isStr} {Flag.IsSetBuzzer}", ModuleName);
                    }
                    else
                    {
                        Flag.IsSetTowerLed = true;
                        LogService.Instance.Debug($"Flag.IsSetTowerLed {isStr} {Flag.IsSetTowerLed}", ModuleName);
                    }

                }
                else if (message.StartsWith("ACK:MODE/P1"))
                {
                    Flag.IsSetModeLP1 = true;
                    LogService.Instance.Debug($"Flag.IsSetModeLP1 {isStr} {Flag.IsSetModeLP1}", ModuleName);
                }
                else if (message.StartsWith("ACK:MODE/P2"))
                {
                    Flag.IsSetModeLP2 = true;
                    LogService.Instance.Debug($"Flag.IsSetModeLP2 {isStr} {Flag.IsSetModeLP2}", ModuleName);
                }

                else if (message.StartsWith("ACK:ERROR/CLEAR"))
                {
                    Flag.IsClearError = true;
                    LogService.Instance.Debug($"Flag.IsClearError {isStr} {Flag.IsClearError}", ModuleName);
                }
                else if (message.StartsWith("INF:CSTID/P1"))
                {
                    string[] strs = message.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    int index = message.LastIndexOf("/");
                    if (strs.Length < 3)
                    {
                        var tmp = Utils.TryFindResource("CarrierIDFormatErrStr", "Carrier Id format is not correct");
                        LogService.Instance.Debug("{tmp}", ModuleName);
                    }
                    else
                    {
                        LP1CarrierID = message.Substring(index + 1).Trim(';').Trim();
                        Flag.IsGetLP1CarrierID = true;
                        LogService.Instance.Debug($"Flag.IsGetLP1CarrierID {isStr} {Flag.IsGetLP1CarrierID}", ModuleName);
                    }
                }
                else if (message.StartsWith("INF:CSTID/P2"))
                {
                    string[] strs = message.Split(new char[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
                    int index = message.LastIndexOf("/");
                    if (strs.Length < 3)
                    {
                        var tmp = Utils.TryFindResource("CarrierIDFormatErrStr", "Carrier Id format is not correct");
                        LogService.Instance.Debug("{tmp}", ModuleName);
                    }
                    else
                    {
                        LP2CarrierID = message.Substring(index + 1).Trim(';').Trim();
                        Flag.IsGetLP2CarrierID = true;
                        LogService.Instance.Debug($"Flag.IsGetLP2CarrierID {isStr} {Flag.IsGetLP2CarrierID}", ModuleName);
                    }
                }
                else if (message.StartsWith("INF:MAPDT/P1"))
                {

                    if (GetMappingFromMessage(eLoadPort.LP1, message, out string mapping))
                    {
                        LP1Mapping = mapping;
                        Flag.IsGetLP1Mapping = true;
                        LogService.Instance.Debug($"Flag.IsGetLP1Mapping {isStr} {Flag.IsGetLP1Mapping}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:MAPDT/P2"))
                {

                    if (GetMappingFromMessage(eLoadPort.LP2, message, out string mapping))
                    {
                        LP2Mapping = mapping;
                        Flag.IsGetLP2Mapping = true;
                        LogService.Instance.Debug($"Flag.IsGetLP2Mapping {isStr} {Flag.IsGetLP2Mapping}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:STATE/TRACK/"))
                {
                    if (GetPresentState(message, out bool arm1Present, out bool arm2Present, out bool alignPresent))
                    {
                        Flag.IsARM1_Present = arm1Present;
                        Flag.IsARM2_Present = arm2Present;
                        Flag.IsAligner_Present = alignPresent;
                        Flag.IsTrackState = true;
                        LogService.Instance.Debug($"Flag.IsTrackState {isStr} {Flag.IsTrackState}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:CLOSE/P1"))
                {
                    Flag.IsCloseLP1 = true;
                    LogService.Instance.Debug($"Flag.IsCloseLP1 {isStr} {Flag.IsCloseLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:CLOSE/P2"))
                {
                    Flag.IsCloseLP2 = true;
                    LogService.Instance.Debug($"Flag.IsCloseLP2 {isStr} {Flag.IsCloseLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:OPEN/P1"))
                {
                    Flag.IsOpenLP1 = true;
                    LogService.Instance.Debug($"Flag.IsOpenLP1 {isStr} {Flag.IsOpenLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:OPEN/P2"))
                {
                    Flag.IsOpenLP2 = true;
                    LogService.Instance.Debug($"Flag.IsOpenLP2 {isStr} {Flag.IsOpenLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:CLOSE/P1"))
                {
                    Flag.IsCloseLP1 = true;
                    LogService.Instance.Debug($"Flag.IsCloseLP1 {isStr} {Flag.IsCloseLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:CLOSE/P2"))
                {
                    Flag.IsCloseLP2 = true;
                    LogService.Instance.Debug($"Flag.IsCloseLP2 {isStr} {Flag.IsCloseLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:LOCK/P1"))
                {
                    Flag.IsLockLP1 = true;
                    LogService.Instance.Debug($"Flag.IsLockLP1 {isStr} {Flag.IsLockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:LOCK/P2"))
                {
                    Flag.IsLockLP2 = true;
                    LogService.Instance.Debug($"Flag.IsLockLP2 {isStr} {Flag.IsLockLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:UNLOCK/P1"))
                {
                    Flag.IsUnLockLP1 = true;
                    LogService.Instance.Debug($"Flag.IsUnLockLP1 {isStr} {Flag.IsUnLockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:UNLOCK/P2"))
                {
                    Flag.IsUnLockLP2 = true;
                    LogService.Instance.Debug($"Flag.IsUnLockLP2 {isStr} {Flag.IsUnLockLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:DOCK/P1"))
                {
                    Flag.IsDockLP1 = true;
                    LogService.Instance.Debug($"Flag.IsDockLP1 {isStr} {Flag.IsDockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:DOCK/P2"))
                {
                    Flag.IsDockLP2 = true;
                    LogService.Instance.Debug($"Flag.IsDockLP2 {isStr} {Flag.IsDockLP2}", ModuleName);
                }

                else if (message.StartsWith("INF:UNDOCK/P1"))
                {
                    Flag.IsUnDockLP1 = true;
                    LogService.Instance.Debug($"Flag.IsUnDockLP1 {isStr} {Flag.IsUnDockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:UNDOCK/P2"))
                {
                    Flag.IsUnDockLP2 = true;
                    LogService.Instance.Debug($"Flag.IsUnDockLP2 {isStr} {Flag.IsUnDockLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:LOAD/ROB"))
                {
                    if (message.Contains("P1"))
                    {
                        Flag.IsPickFromLP1 = true;
                        LogService.Instance.Debug($"Flag.IsPickFromLP1 {isStr} {Flag.IsPickFromLP1}", ModuleName);
                    }
                    else if (message.Contains("P2"))
                    {
                        Flag.IsPickFromLP2 = true;
                        LogService.Instance.Debug($"Flag.IsPickFromLP2 {isStr} {Flag.IsPickFromLP2}", ModuleName);
                    }
                    else if (message.Contains("ALIGN"))
                    {
                        Flag.IsPickFromAligner = true;
                        LogService.Instance.Debug($"Flag.IsPickFromAligner {isStr} {Flag.IsPickFromAligner}", ModuleName);
                    }
                    else if (message.Contains("TRN"))
                    {
                        Flag.IsPickFromFlipper = true;
                        LogService.Instance.Debug($"Flag.IsPickFromFlipper {isStr} {Flag.IsPickFromFlipper}", ModuleName);
                    }
                    else if (message.Contains("LL"))
                    {
                        Flag.IsPickFromStage = true;
                        LogService.Instance.Debug($"Flag.IsPickFromStage {isStr} {Flag.IsPickFromStage}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:UNLOAD/ROB"))
                {
                    if (message.Contains("P1"))
                    {
                        Flag.IsPlaceToLP1 = true;
                        LogService.Instance.Debug($"Flag.IsPlaceToLP1 {isStr} {Flag.IsPlaceToLP1}", ModuleName);
                    }
                    else if (message.Contains("P2"))
                    {
                        Flag.IsPlaceToLP2 = true;
                        LogService.Instance.Debug($"Flag.IsPlaceToLP2 {isStr} {Flag.IsPlaceToLP2}", ModuleName);
                    }
                    else if (message.Contains("ALIGN"))
                    {
                        Flag.IsPlaceToAligner = true;
                        LogService.Instance.Debug($"Flag.IsPlaceToAligner {isStr} {Flag.IsPlaceToAligner}", ModuleName);
                    }
                    else if (message.Contains("TRN"))
                    {
                        Flag.IsPlaceToFlipper = true;
                        LogService.Instance.Debug($"Flag.IsPlaceToFlipper {isStr} {Flag.IsPlaceToFlipper}", ModuleName);
                    }
                    else if (message.Contains("LL"))
                    {
                        Flag.IsPlaceToStage = true;
                        LogService.Instance.Debug($"Flag.IsPlaceToStage {isStr} {Flag.IsPlaceToStage}", ModuleName);
                    }

                }
                else if (message.StartsWith("EVT:SIGSTAT/SYSTEM"))
                {
                    var state = message.Substring(message.LastIndexOf("/") + 1);
                    uint num = Convert.ToUInt32(state, 16);
                    EFEMDevice.EFEMIOState.DoorOpen = (num >> 0 & 0x00000001) == 1;
                    if (EFEMDevice.EFEMIOState.DoorOpen)
                    {
                        var tmp = Utils.TryFindResource("DoorOpenStr", "Door is open");
                        LogService.Instance.Error(tmp, ModuleName);
                    }
                    EFEMDevice.EFEMIOState.PressureAbnormal = (num >> 1 & 0x00000001) == 1;
                    if (EFEMDevice.EFEMIOState.PressureAbnormal)
                    {
                        var tmp = Utils.TryFindResource("PressureAbnormalStr", "Pressure is abnormal");
                        LogService.Instance.Error(tmp, ModuleName);
                    }
                    EFEMDevice.EFEMIOState.VaccumAbnormal = (num >> 2 & 0x00000001) == 1;
                    if (EFEMDevice.EFEMIOState.VaccumAbnormal)
                    {
                        var tmp = Utils.TryFindResource("VaccumAbnormalStr", "Pressure is abnormal");
                        LogService.Instance.Error(tmp, ModuleName);
                    }
                    EFEMDevice.EFEMIOState.LP1FoupOn = (num >> 3 & 0x00000001) == 1;

                    if (EFEMDevice.EFEMIOState.LP1FoupOn != LP1OldState)
                    {
                        ProcessLP1OnOff();
                    }
                    LP1OldState = EFEMDevice.EFEMIOState.LP1FoupOn;

                    EFEMDevice.EFEMIOState.LP2FoupOn = (num >> 4 & 0x00000001) == 1;
                    if (EFEMDevice.EFEMIOState.LP2FoupOn != LP2OldState)
                    {
                        ProcessLP2OnOff();
                    }
                    LP2OldState = EFEMDevice.EFEMIOState.LP2FoupOn;

                    if (EFEMDevice.EFEMIOState.DoorOpen || EFEMDevice.EFEMIOState.VaccumAbnormal || EFEMDevice.EFEMIOState.PressureAbnormal)
                    {
                        GlobalData.EmergencyStop = true;
                        LogService.Instance.Warn($"GlobalData.EmergencyStop is {GlobalData.EmergencyStop}");
                    }

                }

                string response = message.Replace("INF:", "ACK:") + ";\r";
                Client!.SendString(response);
                str = Utils.TryFindResource("EndStr", "end");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
            }


        }


        /// <summary>
        /// 检查Mapping是否正常
        /// </summary>
        /// <param name="mapping"></param>
        /// <returns></returns>
        public virtual bool IsMappingCorrect(string mapping)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            return mapping.All(m => m == '0' || m == '1');
        }

        public virtual string ConvertToSEMIMapping(string mapping)
        {
            string semimapping = "";
            for (int i = 0; i < mapping.Length; i++)
            {
                if (mapping[i] == '1')
                {
                    semimapping += '3';
                }
                else if (mapping[i] == '0')
                {
                    semimapping += '1';
                }
                else
                {
                    semimapping += '2';
                }
            }
            return semimapping;
        }

        /// <summary>
        /// 获取在料状态
        /// </summary>
        /// <param name="ARM1Present">ARM1有料</param>
        /// <param name="ARM2Present">ARM2有料</param>
        /// <param name="AlignerPresent">Aligner有料</param>
        /// <returns></returns>
        public virtual bool TrackState(out bool ARM1Present, out bool ARM2Present, out bool AlignerPresent)
        {
            ARM1Present = true;
            ARM2Present = true;
            AlignerPresent = true;
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                ARM1Present = false;
                ARM2Present = false;
                AlignerPresent = false;
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsTrackState = false;
                string cmd = GetTrackStateCommand();
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckProperty(nameof(Flag.IsTrackState), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                ARM1Present = Flag.IsARM1_Present;
                ARM2Present = Flag.IsARM2_Present;
                AlignerPresent = Flag.IsAligner_Present;
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }



        /// <summary>
        /// 发送获取在料状态
        /// </summary>
        /// <returns></returns>
        public virtual bool SendGetFoupStateCommand()
        {
            return true;
        }


        /// <summary>
        /// 检查EFEM是否ready
        /// </summary>
        /// <returns></returns>
        public bool IsReady()
        {
            return CheckProperty(nameof(Flag.IsAckReady), GlobalData.EFEM.NoMoveTimeout);
        }



        #endregion


        protected bool LP1OldState = false;
        protected bool LP2OldState = false;

        private void AddCarrierToCache(int loadPortNum, string carrierID)
        {
            if (GlobalData.EAPCarrierIDDict.ContainsKey(loadPortNum))
            {
                GlobalData.EAPCarrierIDDict[loadPortNum] = carrierID;
            }
            else
            {
                GlobalData.EAPCarrierIDDict.Add(loadPortNum, carrierID);
            }
        }

        /// <summary>
        /// 处理LP1料盒放上或者取下
        /// </summary>
        public void ProcessLP1OnOff()
        {
            int loadPortNum = 1;
            LP1Task = Task.Run(() =>
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

                if (EFEMDevice.EFEMIOState.LP1FoupOn)
                {
                    Task.Delay(5000).Wait();// 等待3秒保证E84通讯完成
                    var tmp = Utils.TryFindResource("LP1FoupOnStr", "LP1 Foup on");
                    LogService.Instance.Info(tmp, ModuleName);

                    if (!GetCarrierID(eLoadPort.LP1, out string carrierID))
                    {
                        var str1 = Utils.TryFindResource("GetCarrierIDStr", "Get carrierID");
                        var str2 = Utils.TryFindResource("FailedStr", "Failed");
                        LogService.Instance.Error($"{str1} {eLoadPort.LP1} {str2}", ModuleName);
                        eap.ReportCarrierIDReadFailed(loadPortNum);
                        eap.ReportAlarm(AlarmType.ReadCarrierIDAlarm);
                        return;
                    }
                    eap.ReportCarrierIDAvailable(1, carrierID);
                    LP1CarrierID = carrierID;
                    EFEMDevice.LP1.CarrierID = carrierID;
                    AddCarrierToCache(loadPortNum, carrierID);
                    var tuple = new Tuple<eLoadPort, string>(eLoadPort.LP1, carrierID);
                    WeakReferenceMessenger.Default.Send(tuple, Commons.TOKEN_UPDATE_CARRIER_ID);
                    eap.ReportMaterialArrived(loadPortNum, carrierID);

                    //if (!Lock(eLoadPort.LP1))
                    //{
                    //    str = Utils.TryFindResource("LockFailedStr", "Lock Failed");
                    //    LogService.Instance.Error(str, ModuleName);
                    //    eap.ReportAlarm(AlarmType.LockUnlockAlarm);
                    //    return;
                    //}
                    //eap.ReportCarrierClamped(loadPortNum, carrierID);

                    //if (!Dock(eLoadPort.LP1))
                    //{
                    //    str = Utils.TryFindResource("DockFailedStr", "Dock Failed");
                    //    LogService.Instance.Error(str, ModuleName);
                    //    eap.ReportAlarm(AlarmType.DockUndockAlarm);
                    //    return;
                    //}
                    //eap.ReportCarrierDocked(loadPortNum, carrierID);


                }
                else
                {
                    var tmp = Utils.TryFindResource("LP1FoupOffStr", "LP1 Foup off");
                    LogService.Instance.Info(tmp, ModuleName);

                    eap.ReportMaterialRemoved(loadPortNum, EFEMDevice.LP1.CarrierID);
                    eap.ReportReadyToUnload(loadPortNum);//天车可以放下一个了


                    str = Utils.TryFindResource("RemoveCarrierIDByKeyStr", "Remove CarrierID By Key");
                    LogService.Instance.Info($"{str}:{loadPortNum}", ModuleName);
                    if (GlobalData.EAPCarrierIDDict.ContainsKey(loadPortNum))
                    {
                        GlobalData.EAPCarrierIDDict.Remove(loadPortNum);
                    }

                }


            });

        }


        /// <summary>
        /// 处理LP2料盒放上或者取下
        /// </summary>
        public void ProcessLP2OnOff()
        {
            int loadPortNum = 2;
            LP2Task = Task.Run(() =>
             {
                 var str = Utils.TryFindResource("StartStr", "Start");
                 LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);

                 if (EFEMDevice.EFEMIOState.LP2FoupOn)
                 {
                     Task.Delay(5000).Wait();// 等待3秒保证E84通讯完成
                     var tmp = Utils.TryFindResource("LP2FoupOnStr", "LP2 Foup on");
                     LogService.Instance.Info(tmp, ModuleName);
                     if (!GetCarrierID(eLoadPort.LP2, out string carrierID))
                     {
                         var str1 = Utils.TryFindResource("GetCarrierIDStr", "Get carrierID");
                         var str2 = Utils.TryFindResource("FailedStr", "Failed");
                         LogService.Instance.Error($"{str1} {eLoadPort.LP2} {str2}", ModuleName);
                         eap.ReportCarrierIDReadFailed(loadPortNum);
                         eap.ReportAlarm(AlarmType.ReadCarrierIDAlarm);
                         return;
                     }
                     eap.ReportCarrierIDAvailable(loadPortNum, carrierID);
                     LP2CarrierID = carrierID;
                     EFEMDevice.LP2.CarrierID = carrierID;
                     AddCarrierToCache(loadPortNum, carrierID);
                     var tuple = new Tuple<eLoadPort, string>(eLoadPort.LP2, carrierID);
                     WeakReferenceMessenger.Default.Send(tuple, Commons.TOKEN_UPDATE_CARRIER_ID);
                     eap.ReportMaterialArrived(loadPortNum, carrierID);

                     //if (!Lock(eLoadPort.LP2))
                     //{
                     //    str = Utils.TryFindResource("LockFailedStr", "Lock Failed");
                     //    LogService.Instance.Error(str, ModuleName);
                     //    eap.ReportAlarm(AlarmType.LockUnlockAlarm);
                     //    return;
                     //}
                     //eap.ReportCarrierClamped(loadPortNum, carrierID);

                     //if (!Dock(eLoadPort.LP2))
                     //{
                     //    str = Utils.TryFindResource("DockFailedStr", "Dock Failed");
                     //    LogService.Instance.Error(str, ModuleName);
                     //    eap.ReportAlarm(AlarmType.DockUndockAlarm);
                     //    return;
                     //}
                     //eap.ReportCarrierDocked(loadPortNum, carrierID);
                 }
                 else
                 {
                     var tmp = Utils.TryFindResource("LP2FoupOffStr", "LP2 Foup off");
                     LogService.Instance.Info(tmp, ModuleName);

                     eap.ReportMaterialRemoved(loadPortNum, EFEMDevice.LP2.CarrierID);
                     eap.ReportReadyToUnload(loadPortNum);//天车可以放下一个了

                     str = Utils.TryFindResource("RemoveCarrierIDByKeyStr", "Remove CarrierID By Key");
                     LogService.Instance.Info($"{str}:{loadPortNum}", ModuleName);
                     if (GlobalData.EAPCarrierIDDict.ContainsKey(loadPortNum))
                     {
                         GlobalData.EAPCarrierIDDict.Remove(loadPortNum);
                     }
                 }
             });
        }

        /// <summary>
        /// 从Aligner取料
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="slot">槽位</param>
        /// <returns></returns>
        public bool PickFromAligner(eARM arm, string slot = "1")
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }

            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm}", ModuleName);
                Flag.IsPickFromAligner = false;
                string cmd = GetPickFromAlignerCommand(arm);
                if (!SendCommand(cmd))
                {
                    return false;
                }
                string tmp = $"SB_{arm}_ALIGNER_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckProperty(nameof(Flag.IsPickFromAligner), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var occupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var unoccupyDevice = eEFEMDevice.ALIGNER;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 从翻转台取料
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="slot">槽位</param>
        /// <returns></returns>
        public bool PickFromFlipper(eARM arm, string slot = "1")
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm}", ModuleName);
                Flag.IsPickFromFlipper = false;
                string cmd = GetPickFromFlipperCommand(arm);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_FLIPPER_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckProperty(nameof(Flag.IsPickFromFlipper), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var occupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var unoccupyDevice = eEFEMDevice.FLIPPER;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 从LoadPort取料
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="loadPort">LoadPort</param>
        /// <param name="slot">槽位</param>
        /// <returns></returns>
        public bool PickFromLoadPort(eARM arm, eLoadPort loadPort, string slot)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm} LoadPort:{loadPort},Slot:{slot}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsPickFromLP1 = false;
                }
                else
                {
                    Flag.IsPickFromLP2 = false;
                }

                string cmd = GetPickFromLoadPortCommand(arm, loadPort, slot);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_{loadPort}_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckProperty(nameof(Flag.IsPickFromLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckProperty(nameof(Flag.IsPickFromLP2), GlobalData.EFEM.MoveTimeout);
                }
                if (!result)
                {
                    return false;
                }
                var occupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var unoccupyDevice = loadPort == eLoadPort.LP1 ? eEFEMDevice.LP1 : eEFEMDevice.LP2;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot,
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 从Stage上取料
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="slot">槽位</param>
        /// <returns></returns>
        public bool PickFromStage(eARM arm, string slot = "1")
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm}", ModuleName);
                Flag.IsPickFromStage = false;
                string cmd = GetPickFromStageCommand(arm);

                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_STAGE_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckProperty(nameof(Flag.IsPickFromStage), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var occupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var unoccupyDevice = eEFEMDevice.STAGE;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 放料到Aligner
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="slot">晶圆的槽位号</param>
        /// <returns></returns>
        public bool PlaceToAligner(eARM arm, string slot = "1")
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm}", ModuleName);
                Flag.IsPlaceToAligner = false;
                string cmd = GetPlaceToAlignerCommand(arm);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_ALIGNER_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckProperty(nameof(Flag.IsPlaceToAligner), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var unoccupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var occupyDevice = eEFEMDevice.ALIGNER;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 放料到翻转台
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="slot">晶圆的槽位号</param>
        /// <returns></returns>
        public bool PlaceToFlipper(eARM arm, string slot = "1")
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm}", ModuleName);
                Flag.IsPlaceToFlipper = false;
                string cmd = GetPlaceToFlipperCommand(arm);
                if (!SendCommand(cmd))
                {
                    return false;
                }
                string tmp = $"SB_{arm}_FLIPPER_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckProperty(nameof(Flag.IsPlaceToFlipper), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var unoccupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var occupyDevice = eEFEMDevice.FLIPPER;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 放料到Loadport
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="loadPort">LoadPort</param>
        /// <param name="slot">槽位号</param>
        /// <returns></returns>
        public bool PlaceToLoadPort(eARM arm, eLoadPort loadPort, string slot)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm} LoadPort:{loadPort},Slot:{slot}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsPlaceToLP1 = false;
                }
                else
                {
                    Flag.IsPlaceToLP2 = false;
                }

                string cmd = GetPlaceToLoadPortCommand(arm, loadPort, slot);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_{loadPort}_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckProperty(nameof(Flag.IsPlaceToLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckProperty(nameof(Flag.IsPlaceToLP2), GlobalData.EFEM.MoveTimeout);
                }
                if (!result)
                {
                    return false;
                }
                var unoccupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var occupyDevice = loadPort == eLoadPort.LP1 ? eEFEMDevice.LP1 : eEFEMDevice.LP2;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot,
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 放料到Stage
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="slot">晶圆的槽位号</param>
        /// <returns></returns>
        public bool PlaceToStage(eARM arm, string slot = "1")
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"ARM:{arm}", ModuleName);
                Flag.IsPlaceToStage = false;
                string cmd = GetPlaceToStageCommand(arm);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                string tmp = $"SB_{arm}_STAGE_GOTO";
                eAnimation animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                if (!CheckProperty(nameof(Flag.IsPlaceToStage), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                var unoccupyDevice = arm == eARM.ARM1 ? eEFEMDevice.ARM1 : eEFEMDevice.ARM2;
                var occupyDevice = eEFEMDevice.STAGE;
                WaferOccupyMessage info = new WaferOccupyMessage()
                {
                    OccupyDevice = occupyDevice,
                    UnoccupyDevice = unoccupyDevice,
                    SlotNum = slot
                };
                UpdateOccupyInfo(info);
                tmp = tmp.Replace("GOTO", "BACK");
                animation = (eAnimation)Enum.Parse(typeof(eAnimation), tmp);
                RunAnimation(animation);
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str1}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 发送命令
        /// </summary>
        /// <param name="cmd">命令</param>
        /// <returns></returns>
        protected bool SendCommand(string cmd)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                if (!IsConnected)
                {
                    for (int i = 0; i < 10; i++)
                    {
                        if (!IsConnected)
                        {
                            str = Utils.TryFindResource("ReconnectEFEMStr", "Reconnect to EFEM");
                            LogService.Instance.Info($"{str}: {i + 1}", ModuleName);
                            Client?.Connect();
                            Thread.Sleep(1000);
                        }

                    }

                }
                if (IsConnected)
                {
                    str = Utils.TryFindResource("SendStr", "SEND");
                    LogService.Instance.Info($"{str}:{cmd.Trim()}", ModuleName);
                    Client!.SendString(cmd);
                    str = Utils.TryFindResource("EndStr", "End");
                    LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{ex}", ModuleName);
            }
            return false;
        }

        /// <summary>
        /// 运行动画
        /// </summary>
        /// <param name="animation"></param>
        private void RunAnimation(eAnimation animation)
        {
            var str = Utils.TryFindResource("AnimationStr", "Animation");
            LogService.Instance.Info($"{str}:{animation}", ModuleName);
            Utils.InvokeOnUIThread(new Action(() =>
            {
                WeakReferenceMessenger.Default.Send(animation.ToString(), Commons.TOKEN_UPDATE_EFEM);
            }));
        }

        /// <summary>
        /// 更新在位信息
        /// </summary>
        /// <param name="info"></param>
        private void UpdateOccupyInfo(WaferOccupyMessage info)
        {
            var str = Utils.TryFindResource("UpdateOccupyInfoStr", "Update occupy info");
            LogService.Instance.Info($"{str}:{info}", ModuleName);
            Utils.InvokeOnUIThread(new Action(() =>
             {
                 WeakReferenceMessenger.Default.Send(info, Commons.TOKEN_UPDATE_EFEM);
             }));
        }

        /// <summary>
        /// 获取Mapping
        /// </summary>
        /// <param name="loadPort">Loadport</param>
        /// <param name="mapping"></param>
        /// <returns></returns>
        public bool GetMapping(eLoadPort loadPort, out string mapping)
        {
            mapping = "";
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                if (GlobalData.EFEM.Brand=="FCD")
                {
                    mapping = "PPPPPPPPPPPPPPPPPPPPPPPPP";
                }
                else
                {
                    mapping = "1111111111111111111111111";
                }
               
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsGetLP1Mapping = false;
                }
                else
                {
                    Flag.IsGetLP2Mapping = false;
                }
                string cmd = GetMappingCommand(loadPort);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckProperty(nameof(Flag.IsGetLP1Mapping), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckProperty(nameof(Flag.IsGetLP2Mapping), GlobalData.EFEM.MoveTimeout);
                }
                if (result)
                {
                    mapping = loadPort == eLoadPort.LP1 ? LP1Mapping : LP2Mapping;
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 上锁
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        public bool Lock(eLoadPort loadPort)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsLockLP1 = false;
                }
                else
                {
                    Flag.IsLockLP2 = false;
                }
                string cmd = GetLockCommand(loadPort);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckProperty(nameof(Flag.IsLockLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckProperty(nameof(Flag.IsLockLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 松开
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        public bool Unlock(eLoadPort loadPort)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsUnLockLP1 = false;
                }
                else
                {
                    Flag.IsUnLockLP2 = false;
                }
                string cmd = GetUnlockCommand(loadPort);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckProperty(nameof(Flag.IsUnLockLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckProperty(nameof(Flag.IsUnLockLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// Dock LoadPort
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        public bool Dock(eLoadPort loadPort)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsDockLP1 = false;
                }
                else
                {
                    Flag.IsDockLP2 = false;
                }
                string cmd = GetDockCommand(loadPort);
                if (!SendCommand(cmd))
                {
                    return false;
                }
                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckProperty(nameof(Flag.IsDockLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckProperty(nameof(Flag.IsDockLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// Undock LoadPort
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        public bool Undock(eLoadPort loadPort)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsUnDockLP1 = false;
                }
                else
                {
                    Flag.IsUnDockLP2 = false;
                }
                string cmd = GetUndockCommand(loadPort);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckProperty(nameof(Flag.IsUnDockLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckProperty(nameof(Flag.IsUnDockLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 打开LoadPort
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        public bool OpenLoadPort(eLoadPort loadPort)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsOpenLP1 = false;
                }
                else
                {
                    Flag.IsOpenLP2 = false;
                }
                string cmd = GetOpenLoadPortCommand(loadPort);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckProperty(nameof(Flag.IsOpenLP1), GlobalData.EFEM.OpenCloseTimeout);
                }
                else
                {
                    result = CheckProperty(nameof(Flag.IsOpenLP2), GlobalData.EFEM.OpenCloseTimeout);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 关闭LoadPort
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        public bool CloseLoadPort(eLoadPort loadPort)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsCloseLP1 = false;
                }
                else
                {
                    Flag.IsCloseLP2 = false;
                }
                string cmd = GetCloseLoadPortCommand(loadPort);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckProperty(nameof(Flag.IsCloseLP1), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckProperty(nameof(Flag.IsCloseLP2), GlobalData.EFEM.MoveTimeout);
                }
                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 所有部件回零
        /// </summary>
        /// <returns></returns>
        public bool HomeAll()
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsHomeAll = false;
                string cmd = GetHomeAllCommand();
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckProperty(nameof(Flag.IsHomeAll), GlobalData.EFEM.InitTimeout))
                {
                    return false;
                }
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }



        /// <summary>
        /// 获取CarrierID
        /// </summary>
        /// <param name="loadPort"></param>
        /// <param name="carrierID"></param>
        /// <returns></returns>
        public bool GetCarrierID(eLoadPort loadPort, out string carrierID)
        {
            carrierID = "";
            if (!GlobalData.EnableGetCarrierID || !GlobalData.CommonConfig.EFEMEnable)
            {
                if (loadPort == eLoadPort.LP1)
                {
                    carrierID = "AAAAAA";
                    return true;
                }
                else
                {
                    carrierID = "BBBBBB";
                    return true;
                }

            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsGetLP1CarrierID = false;
                }
                else
                {
                    Flag.IsGetLP2CarrierID = false;
                }
                string cmd = GetCarrierIDCommand(loadPort);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckProperty(nameof(Flag.IsGetLP1CarrierID), GlobalData.EFEM.MoveTimeout);
                }
                else
                {
                    result = CheckProperty(nameof(Flag.IsGetLP2CarrierID), GlobalData.EFEM.MoveTimeout);
                }
                if (result)
                {
                    carrierID = loadPort == eLoadPort.LP1 ? LP1CarrierID : LP2CarrierID;
                }

                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 寻边
        /// </summary>
        /// <returns></returns>
        public bool Align(double angle = 0)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsAlign = false;
                string cmd = GetAlignCommand(angle);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckProperty(nameof(Flag.IsAlign), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }


        /// <summary>
        /// 清除错误
        /// </summary>
        /// <returns></returns>
        public bool ClearError()
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsClearError = false;
                string cmd = GetClearErrorCommand();
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckProperty(nameof(Flag.IsClearError), GlobalData.EFEM.NoMoveTimeout))
                {
                    return false;
                }
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 设置模式
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <param name="mode">模式</param>
        /// <returns></returns>
        public bool SetMode(eLoadPort loadPort, eEFEMMode mode)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                Flag.IsSetModeNow = true;
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsSetModeLP1 = false;
                }
                else
                {
                    Flag.IsSetModeLP2 = false;
                }
                string cmd = GetSetModeCommand(loadPort, mode);
                if (!SendCommand(cmd))
                {
                    return false;
                }
                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckProperty(nameof(Flag.IsSetModeLP1), GlobalData.EFEM.NoMoveTimeout);
                }
                else
                {
                    result = CheckProperty(nameof(Flag.IsSetModeLP2), GlobalData.EFEM.NoMoveTimeout);
                }

                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                if (result)
                {
                    var carrierID = loadPort == eLoadPort.LP1 ? LP1CarrierID : LP2CarrierID;
                    eap.ReportAccessModeChanged((int)loadPort, carrierID, (int)mode);
                }
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }


        /// <summary>
        /// 获取模式
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <param name="mode">模式</param>
        /// <returns></returns>
        public bool GetMode(eLoadPort loadPort, out eEFEMMode mode)
        {
            mode = eEFEMMode.AUTO;
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                LogService.Instance.Debug($"LoadPort:{loadPort}", ModuleName);
                Flag.IsGetModeNow = true;
                if (loadPort == eLoadPort.LP1)
                {
                    Flag.IsGetModeLP1 = false;
                }
                else
                {
                    Flag.IsGetModeLP2 = false;
                }
                string cmd = GetModeCommand(loadPort, mode);
                if (!SendCommand(cmd))
                {
                    return false;
                }
                var result = false;
                if (loadPort == eLoadPort.LP1)
                {
                    result = CheckProperty(nameof(Flag.IsGetModeLP1), GlobalData.EFEM.NoMoveTimeout);
                }
                else
                {
                    result = CheckProperty(nameof(Flag.IsGetModeLP2), GlobalData.EFEM.NoMoveTimeout);
                }

                var str1 = Utils.TryFindResource("SucceedStr", "Succeed");
                var str2 = Utils.TryFindResource("FailedStr", "Failed");
                string msg = result ? str1 : str2;
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {msg}", ModuleName);
                return result;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 设置塔灯
        /// </summary>
        /// <param name="ledType">灯类型</param>
        /// <param name="state">状态</param>
        /// <returns></returns>
        public bool SetTowerLed(eTowerLed ledType, eLedState state)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                if (state == eLedState.KEEP)
                {
                    return true;
                }
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsSetTowerLed = false;
                string cmd = GetSetTowerLedCommand(ledType, state);
                if (!SendCommand(cmd))
                {
                    return false;
                }
                var tuple = new Tuple<eTowerLed, eLedState>(ledType, state);
                WeakReferenceMessenger.Default.Send<Tuple<eTowerLed, eLedState>, string>(tuple, Commons.TOKEN_UPDATE_TOWER_LED);
                //if (!CheckProperty(nameof(Flag.IsSetTowerLed), GlobalData.EFEM.NoMoveTimeout))
                //{
                //    return false;
                //}
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 设置蜂鸣器
        /// </summary>
        /// <param name="state">状态</param>
        /// <returns></returns>
        public bool SetBuzzer(eBuzzerState state)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                if (state == eBuzzerState.KEEP)
                {
                    return true;
                }
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsSetBuzzer = false;
                string cmd = GetSetBuzzerCommand(state);
                if (!SendCommand(cmd))
                {
                    return false;
                }
                WeakReferenceMessenger.Default.Send<object, string>(state, Commons.TOKEN_UPDATE_BUZZER);
                //if (!CheckProperty(nameof(Flag.IsSetBuzzer), GlobalData.EFEM.NoMoveTimeout))
                //{
                //    return false;
                //}
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 走到Stage等待位
        /// </summary>
        /// <param name="arm"></param>
        /// <returns></returns>
        public bool GoToStage(eARM arm)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                Flag.IsGoToStage = false;
                string cmd = GetGoToStageCommand(arm);
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckProperty(nameof(Flag.IsGoToStage), GlobalData.EFEM.MoveTimeout))
                {
                    return false;
                }
                str = Utils.TryFindResource("SucceedStr", "Succeed");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{MethodBase.GetCurrentMethod()?.Name}-{ex}", ModuleName);
                return false;
            }
        }







    }
}
