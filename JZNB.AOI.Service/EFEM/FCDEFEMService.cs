using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Service.EAP;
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
    public class FCDEFEMService : BaseEFEMService
    {
        public FCDEFEMService(EAPService eap) : base(eap)
        {

        }
        /// <summary>
        /// 获取从Aligner取料的命令
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <returns></returns>
        protected override string GetPickFromAlignerCommand(eARM arm)
        {
            return $"MOV:LOAD/ALIGNER/1/0/{(int)arm};\r";
        }

        /// <summary>
        /// 获取从LoadPort取料的命令
        /// </summary>
        /// <param name="arm">手表</param>
        /// <param name="loadPort">LoadPort</param>
        /// <param name="slot">槽位号</param>
        /// <returns></returns>
        protected override string GetPickFromLoadPortCommand(eARM arm, eLoadPort loadPort, string slot)
        {
            return $"MOV:LOAD/{loadPort.ToString()}/{slot}/0/{(int)arm};\r";
        }

        /// <summary>
        /// 获取从Stage取料的命令
        /// </summary>
        /// <param name="arm"></param>
        /// <returns></returns>
        protected override string GetPickFromStageCommand(eARM arm)
        {
            return $"MOV:LOAD/TOOL1/1/0/{(int)arm};\r";
        }

        /// <summary>
        /// 获取放料到Aligner命令
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <returns></returns>
        protected override string GetPlaceToAlignerCommand(eARM arm)
        {
            return $"MOV:UNLOAD/ALIGNER/1/0/{(int)arm};\r";
        }


        /// <summary>
        /// 获取放料到LoadPort命令
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <param name="loadPort">LoadPort</param>
        /// <param name="slot">槽位</param>
        /// <returns></returns>
        protected override string GetPlaceToLoadPortCommand(eARM arm, eLoadPort loadPort, string slot)
        {
            return $"MOV:UNLOAD/{loadPort.ToString()}/{slot}/0/{(int)arm};\r";
        }

        /// <summary>
        /// 获取放料到Stage命令
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <returns></returns>
        protected override string GetPlaceToStageCommand(eARM arm)
        {
            return $"MOV:UNLOAD/TOOL1/1/0/{(int)arm};\r";
        }


        /// <summary>
        /// 获取Mapping命令
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        protected override string GetMappingCommand(eLoadPort loadPort)
        {
            return $"GET:MAPDT/{loadPort.ToString()};\r";
        }

        /// <summary>
        /// 获取上锁命令
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <returns></returns>
        protected override string GetLockCommand(eLoadPort loadPort)
        {
            return $"MOV:LOCK/{loadPort.ToString()};\r";
        }

        /// <summary>
        /// 获取松开命令
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        protected override string GetUnlockCommand(eLoadPort loadPort)
        {
            return $"MOV:UNLOCK/{loadPort.ToString()};\r";
        }

        /// <summary>
        /// 获取Dock命令
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        protected override string GetDockCommand(eLoadPort loadPort)
        {
            return $"MOV:DOCK/{loadPort.ToString()};\r";
        }

        /// <summary>
        /// 获取Undock命令
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <returns></returns>
        protected override string GetUndockCommand(eLoadPort loadPort)
        {
            return $"MOV:UNDOCK/{loadPort.ToString()};\r";
        }

        /// <summary>
        /// 获取打开LoadPort命令
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <returns></returns>
        protected override string GetOpenLoadPortCommand(eLoadPort loadPort)
        {
            return $"MOV:OPEN/{loadPort.ToString()};\r";
        }

        /// <summary>
        /// 获取关闭LoadPort命令
        /// </summary>
        /// <param name="loadPort"></param>
        /// <returns></returns>
        protected override string GetCloseLoadPortCommand(eLoadPort loadPort)
        {
            return $"MOV:CLOSE/{loadPort.ToString()};\r";
        }

        /// <summary>
        /// 主动获取有无Foup查询命令
        /// </summary>
        /// <returns></returns>
        protected override string GetFoupStateCommand(eLoadPort loadPort)
        {
            return $"GET:STATE/{loadPort};\r";
        }

        /// <summary>
        /// 获取CarrierID命令
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <returns></returns>
        protected override string GetCarrierIDCommand(eLoadPort loadPort)
        {
            return $"GET:CSTID/{loadPort.ToString()};\r";
        }

        /// <summary>
        /// 获取Align命令
        /// </summary>
        /// <returns></returns>
        protected override string GetAlignCommand(double angle)
        {
            return $"MOV:ALIGN/A{angle.ToString("F2").PadLeft(6,'0')};\r";
        }

        public override bool SetAlignAngle(double angle)
        {
            return true;
        }

        /// <summary>
        /// 获取清除错误指令
        /// </summary>
        /// <returns></returns>
        protected override string GetClearErrorCommand()
        {
            return $"SET:ALARM/CLEAR;\r";
        }

        /// <summary>
        /// 获取设置模式指令
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <param name="mode">模式</param>
        /// <returns></returns>
        protected override string GetSetModeCommand(eLoadPort loadPort, eEFEMMode mode)
        {
            return $"SET:MODE/{loadPort.ToString()}/{mode.ToString()};\r";
        }

        /// <summary>
        /// 获取设置塔灯的命令
        /// </summary>
        /// <param name="ledType">灯</param>
        /// <param name="state">状态</param>
        /// <returns></returns>
        protected override string GetSetTowerLedCommand(eTowerLed ledType, eLedState state)
        {
            var ledState = "";
            if (state == eLedState.BLINK)
            {
                ledState = "FLASH_SLOW";
            }
            else
            {
                ledState = state.ToString();
            }
            return $"SET:TOWER/{ledType}/{ledState};\r";
        }

        /// <summary>
        /// 获取设置蜂鸣器命令
        /// </summary>
        /// <param name="state">状态</param>
        /// <returns></returns>
        protected override string GetSetBuzzerCommand(eBuzzerState state)
        {
            return $"SET:TOWER/BUZZER/{state};\r";
        }

        /// <summary>
        /// 走到Stage等待位
        /// </summary>
        /// <param name="arm">手臂</param>
        /// <returns></returns>
        protected override string GetGoToStageCommand(eARM arm)
        {
            return $"MOV:GOTO/TOOL1/1/{(int)arm}/DOWN;\r";
        }

        /// <summary>
        /// 从接收到的消息解析出mapping
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <param name="message">消息</param>
        /// <param name="mapping"></param>
        /// <returns></returns>
        protected override bool GetMappingFromMessage(eLoadPort loadPort, string message, out string mapping)
        {

            mapping = "";
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                string find = "MAPDT/" + loadPort.ToString() + "/";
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
        /// 检查Mapping是否正常
        /// </summary>
        /// <param name="mapping"></param>
        /// <returns></returns>
        public override bool IsMappingCorrect(string mapping)
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            return mapping.Any(m => m == 'E' || m == 'P');
        }

        /// <summary>
        /// 转换成正常的mapping信息
        /// </summary>
        /// <param name="mapping"></param>
        /// <returns></returns>
        public override string ConvertToSEMIMapping(string mapping)
        {
            string semimapping = "";
            for (int i = 0; i < mapping.Length; i++)
            {
                if (mapping[i] == 'P')
                {
                    semimapping += '3';
                }
                else if (mapping[i] == 'E')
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

        protected override void HandleMessage(string message)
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
                else if (message.StartsWith("INF:GOTO/"))
                {
                    Flag.IsGoToStage = true;
                    LogService.Instance.Debug($"Flag.IsGoToStage {isStr} {Flag.IsGoToStage}", ModuleName);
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
                else if (message.StartsWith("ACK:TOWER"))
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
                else if (message.StartsWith("INF:MODE/LP1"))
                {
                    if (Flag.IsSetModeNow)
                    {
                        Flag.IsSetModeNow = false;
                        Flag.IsSetModeLP1 = true;
                        LogService.Instance.Debug($"Flag.IsSetModeLP1 {isStr} {Flag.IsSetModeLP1}", ModuleName);
                    }
                    else if (Flag.IsGetModeNow)
                    {
                        Flag.IsGetModeNow = false;
                        Flag.IsGetModeLP1 = true;
                        LogService.Instance.Debug($"Flag.IsGetModeLP1 {isStr} {Flag.IsGetModeLP1}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:MODE/LP2"))
                {
                    if (Flag.IsSetModeNow)
                    {
                        Flag.IsSetModeNow = false;
                        Flag.IsSetModeLP2 = true;
                        LogService.Instance.Debug($"Flag.IsSetModeLP2 {isStr} {Flag.IsSetModeLP2}", ModuleName);
                    }
                    else if (Flag.IsGetModeNow)
                    {
                        Flag.IsGetModeNow = false;
                        Flag.IsGetModeLP2 = true;
                        LogService.Instance.Debug($"Flag.IsGetModeLP2 {isStr} {Flag.IsGetModeLP2}", ModuleName);
                    }

                }

                else if (message.StartsWith("INF:ALARM/CLEAR/NORMAL"))
                {
                    Flag.IsClearError = true;
                    LogService.Instance.Debug($"Flag.IsClearError {isStr} {Flag.IsClearError}", ModuleName);
                }
                else if (message.StartsWith("INF:CSTID/LP1"))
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
                else if (message.StartsWith("INF:CSTID/LP2"))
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
                else if (message.StartsWith("INF:MAPDT/LP1"))
                {

                    if (GetMappingFromMessage(eLoadPort.LP1, message, out string mapping))
                    {
                        LP1Mapping = mapping;
                        Flag.IsGetLP1Mapping = true;
                        LogService.Instance.Debug($"Flag.IsGetLP1Mapping {isStr} {Flag.IsGetLP1Mapping}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:MAPDT/LP2"))
                {

                    if (GetMappingFromMessage(eLoadPort.LP2, message, out string mapping))
                    {
                        LP2Mapping = mapping;
                        Flag.IsGetLP2Mapping = true;
                        LogService.Instance.Debug($"Flag.IsGetLP2Mapping {isStr} {Flag.IsGetLP2Mapping}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:MAPDT/WTR/"))
                {
                    str = message.Replace("INF:MAPDT/WTR/", "");
                    str = str.Substring(0, str.IndexOf("/"));
                    if (str.Length != 2 || str.Any(m => m != 'E' && m != 'P'))
                    {
                        str = Utils.TryFindResource("PresentMessageErrorStr", "Present Message Error");
                        LogService.Instance.Error($"{str}", ModuleName);
                        return;
                    }
                    Flag.IsARM1_Present = str[0] == 'P';
                    Flag.IsARM2_Present = str[1] == 'P';
                    Flag.IsTrackState = true;

                }
                else if (message.StartsWith("INF:MAPDT/ALIGNER/"))
                {
                    str = message.Replace("INF:MAPDT/ALIGNER/","");
                    str = str.Substring(0,str.IndexOf("/"));
                    if (str != "E" && str != "P")
                    {
                        str = Utils.TryFindResource("PresentMessageErrorStr", "Present Message Error");
                        LogService.Instance.Error($"{str}", ModuleName);
                        return;
                    }
                    Flag.IsAligner_Present = str == "P";
                    Flag.IsTrackState = true;

                }
                else if (message.StartsWith("INF:CLOSE/LP1"))
                {
                    Flag.IsCloseLP1 = true;
                    LogService.Instance.Debug($"Flag.IsCloseLP1 {isStr} {Flag.IsCloseLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:CLOSE/LP2"))
                {
                    Flag.IsCloseLP2 = true;
                    LogService.Instance.Debug($"Flag.IsCloseLP2 {isStr} {Flag.IsCloseLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:OPEN/LP1"))
                {
                    Flag.IsOpenLP1 = true;
                    LogService.Instance.Debug($"Flag.IsOpenLP1 {isStr} {Flag.IsOpenLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:OPEN/LP2"))
                {
                    Flag.IsOpenLP2 = true;
                    LogService.Instance.Debug($"Flag.IsOpenLP2 {isStr} {Flag.IsOpenLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:CLOSE/LP1"))
                {
                    Flag.IsCloseLP1 = true;
                    LogService.Instance.Debug($"Flag.IsCloseLP1 {isStr} {Flag.IsCloseLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:CLOSE/LP2"))
                {
                    Flag.IsCloseLP2 = true;
                    LogService.Instance.Debug($"Flag.IsCloseLP2 {isStr} {Flag.IsCloseLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:LOCK/LP1"))
                {
                    Flag.IsLockLP1 = true;
                    LogService.Instance.Debug($"Flag.IsLockLP1 {isStr} {Flag.IsLockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:LOCK/LP2"))
                {
                    Flag.IsLockLP2 = true;
                    LogService.Instance.Debug($"Flag.IsLockLP2 {isStr} {Flag.IsLockLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:UNLOCK/LP1"))
                {
                    Flag.IsUnLockLP1 = true;
                    LogService.Instance.Debug($"Flag.IsUnLockLP1 {isStr} {Flag.IsUnLockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:UNLOCK/LP2"))
                {
                    Flag.IsUnLockLP2 = true;
                    LogService.Instance.Debug($"Flag.IsUnLockLP2 {isStr} {Flag.IsUnLockLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:DOCK/LP1"))
                {
                    Flag.IsDockLP1 = true;
                    LogService.Instance.Debug($"Flag.IsDockLP1 {isStr} {Flag.IsDockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:DOCK/LP2"))
                {
                    Flag.IsDockLP2 = true;
                    LogService.Instance.Debug($"Flag.IsDockLP2 {isStr} {Flag.IsDockLP2}", ModuleName);
                }

                else if (message.StartsWith("INF:UNDOCK/LP1"))
                {
                    Flag.IsUnDockLP1 = true;
                    LogService.Instance.Debug($"Flag.IsUnDockLP1 {isStr} {Flag.IsUnDockLP1}", ModuleName);
                }
                else if (message.StartsWith("INF:UNDOCK/LP2"))
                {
                    Flag.IsUnDockLP2 = true;
                    LogService.Instance.Debug($"Flag.IsUnDockLP2 {isStr} {Flag.IsUnDockLP2}", ModuleName);
                }
                else if (message.StartsWith("INF:LOAD/"))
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
                    else if (message.Contains("TOOL"))
                    {
                        Flag.IsPickFromStage = true;
                        LogService.Instance.Debug($"Flag.IsPickFromStage {isStr} {Flag.IsPickFromStage}", ModuleName);
                    }

                }
                else if (message.StartsWith("INF:UNLOAD"))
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
                    else if (message.Contains("TOOL"))
                    {
                        Flag.IsPlaceToStage = true;
                        LogService.Instance.Debug($"Flag.IsPlaceToStage {isStr} {Flag.IsPlaceToStage}", ModuleName);
                    }

                }
                else if (message.StartsWith("EVT:SIGSTAT/IO1"))
                {
                    var state = message.Substring(message.LastIndexOf("/") + 1);
                    uint num = Convert.ToUInt32(state, 16);

                    EFEMDevice.EFEMIOState.EMOOccur = (num >> 8 & 0x00000001) == 0;
                    if (EFEMDevice.EFEMIOState.EMOOccur)
                    {
                        var tmp = Utils.TryFindResource("EMOOccurStr", "EMO Occur");
                        LogService.Instance.Warn(tmp, ModuleName);
                    }
                    EFEMDevice.EFEMIOState.DoorOpen = (num >> 9 & 0x00000001) == 1;
                    if (EFEMDevice.EFEMIOState.DoorOpen)
                    {
                        var tmp = Utils.TryFindResource("DoorOpenStr", "Door is open");
                        LogService.Instance.Warn(tmp, ModuleName);
                    }

                    EFEMDevice.EFEMIOState.PressureAbnormal = (num & 0x00000001) == 0 | (num >> 5 & 0x00000001) == 0;
                    if (EFEMDevice.EFEMIOState.PressureAbnormal)
                    {
                        var tmp = Utils.TryFindResource("PressureAbnormalStr", "Pressure is abnormal");
                        LogService.Instance.Warn(tmp, ModuleName);
                    }
                    EFEMDevice.EFEMIOState.VaccumAbnormal = (num >> 1 & 0x00000001) == 0;
                    if (EFEMDevice.EFEMIOState.VaccumAbnormal)
                    {
                        var tmp = Utils.TryFindResource("VaccumAbnormalStr", "Vaccum is abnormal");
                        LogService.Instance.Warn(tmp, ModuleName);
                    }
                    if (GlobalData.CommonConfig.CheckEFEMIOEnable)
                    {
                        if (EFEMDevice.EFEMIOState.DoorOpen || EFEMDevice.EFEMIOState.PressureAbnormal
                        || EFEMDevice.EFEMIOState.VaccumAbnormal || EFEMDevice.EFEMIOState.EMOOccur)
                        {
                            GlobalData.EmergencyStop = true;
                            LogService.Instance.Error($"GlobalData.EmergencyStop is {GlobalData.EmergencyStop}");
                        }
                    }

                }
                else if (message.StartsWith("INF:STATE/LP1/"))
                {
                    var strs = message.Split('/',StringSplitOptions.RemoveEmptyEntries);
                    if (strs.Length > 5) 
                    {
                        str = strs[4];
                        EFEMDevice.EFEMIOState.LP1FoupOn = str.ToUpper() == "PRESENT";
                        if (EFEMDevice.EFEMIOState.LP1FoupOn != LP1OldState)
                        {
                            ProcessLP1OnOff();
                        }
                        LP1OldState = EFEMDevice.EFEMIOState.LP1FoupOn;

                    }
                   
                }
                else if (message.StartsWith("INF:STATE/LP2/"))
                {
                    var strs = message.Split('/', StringSplitOptions.RemoveEmptyEntries);
                    if (strs.Length > 5)
                    {
                        str = strs[4];
                        EFEMDevice.EFEMIOState.LP2FoupOn = str.ToUpper() == "PRESENT";
                        if (EFEMDevice.EFEMIOState.LP2FoupOn != LP2OldState)
                        {
                            ProcessLP2OnOff();
                        }
                        LP2OldState = EFEMDevice.EFEMIOState.LP2FoupOn;

                    }
                }
                else if (message.StartsWith("EVT:POD/LP1/"))
                {
                    var state = message.Substring(message.LastIndexOf("/") + 1);
                    EFEMDevice.EFEMIOState.LP1FoupOn = state.ToUpper() == "PRESENT";
                    if (EFEMDevice.EFEMIOState.LP1FoupOn != LP1OldState)
                    {
                        ProcessLP1OnOff();
                    }
                    LP1OldState = EFEMDevice.EFEMIOState.LP1FoupOn;
                }
                else if (message.StartsWith("EVT:POD/LP2/"))
                {
                    var state = message.Substring(message.LastIndexOf("/") + 1);
                    EFEMDevice.EFEMIOState.LP2FoupOn = state.ToUpper() == "PRESENT";
                    if (EFEMDevice.EFEMIOState.LP2FoupOn != LP2OldState)
                    {
                        ProcessLP2OnOff();
                    }
                    LP2OldState = EFEMDevice.EFEMIOState.LP2FoupOn;
                }
                else if (message.StartsWith("EVT:ALARM/"))
                {
                    GlobalData.EmergencyStop = true;
                    LogService.Instance.Warn($"GlobalData.EmergencyStop is {GlobalData.EmergencyStop}");
                    str = message.Replace("EVT:ALARM/", "");
                    var infos = str.Split('/');
                    if (infos.Length > 3)
                    {
                        LogService.Instance.Warn($"Alarm Name :{infos[0]},Type:{infos[1]},Code:{infos[2]}");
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

        public override bool TrackState(out bool ARM1Present, out bool ARM2Present, out bool AlignerPresent)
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
                string cmd = $"GET:MAPDT/WTR;\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckProperty(nameof(Flag.IsTrackState), GlobalData.EFEM.NoMoveTimeout))
                {
                    return false;
                }
                ARM1Present = Flag.IsARM1_Present;
                ARM2Present = Flag.IsARM2_Present;

                Flag.IsTrackState = false;
                cmd = $"GET:MAPDT/ALIGNER;\r";
                if (!SendCommand(cmd))
                {
                    return false;
                }

                if (!CheckProperty(nameof(Flag.IsTrackState), GlobalData.EFEM.NoMoveTimeout))
                {
                    return false;
                }
                AlignerPresent = Flag.IsAligner_Present;

                LogService.Instance.Info($"ARM1Present is {ARM1Present},ARM2Present is {ARM2Present},AlignerPresent is {AlignerPresent}",ModuleName);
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
        /// 发送获取在料状态命令
        /// </summary>
        /// <returns></returns>
        public override bool SendGetFoupStateCommand()
        {
            if (!GlobalData.CommonConfig.EFEMEnable)
            {
                return true;
            }
            try
            {
                var str = Utils.TryFindResource("StartStr", "Start");
                LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
                string cmd = GetFoupStateCommand(eLoadPort.LP1);
                if (!SendCommand(cmd))
                {
                    return false;
                }


                cmd = GetFoupStateCommand(eLoadPort.LP2);
                if (!SendCommand(cmd))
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
