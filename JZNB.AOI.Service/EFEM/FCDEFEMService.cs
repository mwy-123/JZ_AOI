using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.EFEM;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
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
        /// 获取CarrierID命令
        /// </summary>
        /// <param name="loadPort">LoadPort</param>
        /// <returns></returns>
        protected virtual string GetCarrierIDCommand(eLoadPort loadPort)
        {
            return $"GET:CSTID/{loadPort.ToString()};\r";
        }

        /// <summary>
        /// 获取Align命令
        /// </summary>
        /// <returns></returns>
        protected override string GetAlignCommand(double angle)
        {
            return $"MOV:ALIGN/D{angle.ToString("F2")};\r";
        }

        public override bool SetAlignAngle(double angle)
        {
            return true;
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
            if (state== eLedState.BLINK)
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
            return $"MOV:GOTO/TOOL1/{(int)arm}/DOWN";
        }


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


        public override bool CheckMapping(string mapping)
        {
            return mapping.Any(m => m != 'E' && m != 'P');
        }

        public override string ConvertToNormalMapping(string mapping)
        {
            return mapping.Replace("E", "0").Replace("P", "1");
        }
    }
    
}
