using ACS.SPiiPlusNET;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Motion;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.Motion;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Motion
{
    public class IoControl
    {
        public string logModule { get; set; } = "IoControl";
        public Api? Channel { get; set; }

        public bool IsConnected => Channel != null && Channel.IsConnected;

        /// <summary>
        /// IO安全状态变化事件
        /// </summary>
        public event Action<bool>? IOSafetyEvent;

        private ACSIOState? acsIo;

        public IoControl(Api? channel)
        {
            Channel = channel;
            acsIo = NavService.Services!.GetRequiredService<ACSIOState>();
            IOSafetyCheck();
        }

        #region IO操作
        /// <summary>
        /// 读取指定卡的输入位状态
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">IO位</param>
        /// <returns></returns>
        public int ReadInputBit(int nCardID, int nBit)
        {
            if (!IsConnected) return 0;
            try
            {
                string variableName = $"IP{nCardID}";
                object result = Channel!.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (result is int intValue)
                {
                    return (intValue >> nBit & 0x01);
                }
                return 0;
            }
            catch (Exception ex)
            {
                //LogService.Instance.Warn($"读IO输入IP{nCardID}.{nBit}失败: {ex.Message}", logModule);
                return -1;
            }
        }
        private int ReadInputBit(IOInfo ioInfo)
        {
            if (!IsConnected) return 0;

            return ReadInputBit(ioInfo.Card, ioInfo.Bit);
        }
        /// <summary>
        /// 读取指定卡的输出位状态
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">IO位</param>
        /// <returns></returns>
        public bool ReadOutputBit(int nCardID, int nBit)
        {
            if (!IsConnected) return false;

            try
            {
                string variableName = $"OP{nCardID}";
                object result = Channel!.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (result is int doubleValue)
                {
                    int intValue = Convert.ToInt32(doubleValue);
                    return (intValue >> nBit & 0x01) == 1;
                }
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"读IO输出OP{nCardID}.{nBit}失败: {ex.Message}", logModule);
                return false;
            }
        }
        /// <summary>
        /// 读取指定卡的全部输入位状态
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">IO位</param>
        /// <returns></returns>
        public int ReadAllInputBit(int nCardID)
        {
            if (!IsConnected || !GlobalData.CommonConfig.CheckDeviceIOEnable) return 0;
            try
            {
                string variableName = $"IP{nCardID}";
                object result = Channel!.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (result is int intValue)
                {
                    return intValue;
                }
                return 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"读IO输入卡{nCardID}失败: {ex.Message}", logModule);
                return -999;
            }
        }
        /// <summary>
        /// 读取指定卡的全部输出位状态
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">IO位</param>
        /// <returns></returns>
        public int ReadAllOutputBit(int nCardID)
        {
            if (!IsConnected || !GlobalData.CommonConfig.CheckDeviceIOEnable) return 0;

            try
            {
                string variableName = $"OP{nCardID}";
                object result = Channel!.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (result is int intValue)
                {
                    return intValue;
                }
                return 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"读IO输出卡{nCardID}失败: {ex.Message}", logModule);
                return -999;
            }
        }
        /// <summary>
        /// 设置单个输出点
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">IO位</param>
        /// <param name="bValue">写入值</param>
        /// <returns></returns>
        public bool WriteOutputBit(int nCardID, int nBit, bool bValue)
        {
            if (!IsConnected) return false;

            try
            {
                int nValue = bValue ? 1 : 0;
                // 直接设置输出
                Channel!.SetOutput(nCardID, nBit, nValue);

                // 读取当前输出值并更新
                string variableName = $"OP{nCardID}";
                object currentValue = ReadAllOutputBit(nCardID);

                if (currentValue is int currentDouble)
                {
                    int currentInt = currentDouble;
                    int mask = 1 << nBit;

                    int newValue = nValue != 0
                        ? currentInt | mask
                        : currentInt & ~mask;

                    Channel.WriteVariable(newValue, variableName, ProgramBuffer.ACSC_NONE);
                    return true;
                }
                return false;
            }
            catch
            {
                LogService.Instance.Warn($"写IO输出OP{nCardID}.{nBit}失败", logModule);
                return false;
            }
        }
        private bool WriteOutputBit(IOInfo ioInfo, bool value)
        {
            if (!IsConnected) return false;

            return WriteOutputBit(ioInfo.Card, ioInfo.Bit, value);
        }

        /// <summary>
        /// 等待IO 到达指定状态
        /// </summary>
        /// <param name="ioInfo"></param>
        /// <param name="value"></param>
        /// <param name="timeout"></param>
        /// <returns></returns>
        private bool WaitIoArrive(IOInfo ioInfo, bool value, int timeout = 10000)
        {
            try
            {
                if (!IsConnected)
                    return false;
                int curValue;
                int tick = Environment.TickCount;
                do
                {
                    curValue = ReadInputBit(ioInfo.Card, ioInfo.Bit);
                    bool isArrive = (curValue == 1) == value;
                    if (isArrive) return true;
                    Thread.Sleep(50);
                }
                while (Environment.TickCount - tick < timeout);
                string str = curValue == 1 ? "true" : "false";
                LogService.Instance.Warn($"等待IO:{ioInfo.Name}信号失败,当前值{str} 目标值{value}", logModule);
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"等待IO:{ioInfo.Name}信号为{value}异常: {ex.Message}", logModule);
                return false;
            }

        }

        private void IOSafetyCheck()
        {
            string strName = MethodBase.GetCurrentMethod()!.Name;
            Task.Run(async () =>
            {
                bool lodSafe = false;
                IOSafetyEvent?.Invoke(lodSafe);
                while (IsConnected)
                {
                    if (GlobalData.CommonConfig.CheckDeviceIOEnable)
                    {
                        bool newSafe = GetDeviceSafeEMG() && GetDeviceSafeDoor();
                        if (lodSafe != newSafe)
                        {
                            lodSafe = newSafe;
                            IOSafetyEvent?.Invoke(lodSafe);

                            LogService.Instance.Info($"{strName} 状态切换 Value:{lodSafe}", logModule);
                        }
                    }
                    else
                    {
                        if (!lodSafe)
                        {
                            lodSafe = true;
                            IOSafetyEvent?.Invoke(lodSafe);
                            LogService.Instance.Info($"{strName}屏蔽IO安全检查 状态切换Value:{lodSafe}", logModule);
                        }
                    }
                    await Task.Delay(500);
                }
            });
        }
        #endregion

        #region 设置输出信号

        /// <summary>
        /// 设置顶pin气缸
        /// </summary>
        /// <param name="value">true：朝上 fasle：朝下</param>
        /// <returns>是否执行成功</returns>
        public bool SetPinCylinderUp(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutTopPinCylUp, value)) return false;
            //if (!GetIoInfo(iOInfo.OTopPinCylDown, out card, out bit)) return false;
            //if (!WriteOutputBit(card, bit, !value)) return false;
            if (!WaitIoArrive(acsIo.InTopPinCylUpArrive, value)) return false;
            if (!WaitIoArrive(acsIo.InTopPinCylDownArrive, !value)) return false;
            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置大流量模块气缸
        /// </summary>
        /// <param name="value">true：伸出 fasle：缩回</param>
        /// <returns>是否执行成功</returns>
        public bool SetExtendFlowCylinder(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutBigFlowModuleCylOut, value)) return false;
            //if (!GetIoInfo(iOInfo.OBigFlowModuleCylBack, out card, out bit)) return false;
            //if (!WriteOutputBit(card, bit, !value)) return false;
            if (!WaitIoArrive(acsIo.InBigFlowModuleCylOutArrive, value)) return false;
            if (!WaitIoArrive(acsIo.InBigFlowModuleCylBackArrive, !value)) return false;
            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置大流量模块松开
        /// </summary>
        /// <param name="value">true：锁紧 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        public bool SetBigFlowModuleRelease(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutBigFlowModuleRelease, value)) return false;
            //if (!GetIoInfo(iOInfo.OBigFlowModuleRelease, out card, out bit)) return false;
            //if (!WriteOutputBit(card, bit, !value)) return false;
            //if (!WaitIoArrive(acsIo.InBigFlowModuleLockArrive, value)) return false;
            //if (!WaitIoArrive(acsIo.InBigFlowModuleReleaseArrive, !value)) return false;
            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置8寸真空吸附
        /// </summary>
        /// <param name="value">true：吸附 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        public bool SetAttachVacuoFor8Inch(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.Out8InchVacuoAttach, value)) return false;
            if (!WaitIoArrive(acsIo.In8InchAttachVacuo, value)) return false;
            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置12寸真空吸附
        /// </summary>
        /// <param name="value">true：吸附 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        public bool SetAttachVacuoFor12Inch(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);
            SetAttachVacuoFor8Inch(value);

            if (!WriteOutputBit(acsIo!.Out12InchVacuoAttach, value)) return false;
            if (!WaitIoArrive(acsIo.In12InchAttachVacuo, value)) return false;
            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置顶ping真空吸附
        /// </summary>
        /// <param name="value">true：吸附 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        public bool SetTopPinVacuoAttach(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutTopPinVacuoAttach, value)) return false;
            if (!WaitIoArrive(acsIo.InTopPinAttachVacuo, value)) return false;
            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置大流量真空吸附
        /// </summary>
        /// <param name="value">true：吸附 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        public bool SetBigFlowVacuoAttach(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);
            if (!SetBigFlowModuleRelease(!value)) return false;
            if (!WriteOutputBit(acsIo!.OutBigFlowVacuoAttach, value)) return false;
            if (!WaitIoArrive(acsIo!.InBigFlowVacuoAttachArrive, value)) return false;
            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置IR光源点亮
        /// </summary>
        /// <param name="value">true：亮 fasle：灭</param>
        /// <returns>是否执行成功</returns>
        public bool SetIRLightSource(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutIRLightSource, value)) return false;

            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置可见光源点亮
        /// </summary>
        /// <param name="value">true：亮 fasle：灭</param>
        /// <returns>是否执行成功</returns>
        public bool SetVisibleLightSource(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutVisibleLightSource, value)) return false;

            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置XY轴飞拍切换
        /// </summary>
        /// <param name="value">true：X轴 fasle：Y轴</param>
        /// <returns>是否执行成功</returns>
        public bool SetXYAxisFlyToggled(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutXYAxisFlyToggled, value)) return false;

            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置相机飞拍/定拍切换
        /// </summary>
        /// <param name="value">true：定拍 fasle：飞拍</param>
        /// <returns>是否执行成功</returns>
        public bool SetCameraFlyOrFixedToggled(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutCameraFlyOrFixedToggled, value)) return false;

            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置相机定拍触发
        /// </summary>
        /// <param name="value">true：触发 fasle：关闭</param>
        /// <returns>是否执行成功</returns>
        public bool SetCameraFixedTigger(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutCameraFixedTigger, value)) return false;

            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置四色灯绿
        /// </summary>
        /// <param name="value">true：亮 fasle：灭</param>
        /// <returns>是否执行成功</returns>
        public bool SetFourColorLightGreen(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutFourColorLightGreen, value)) return false;

            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置四色灯黄
        /// </summary>
        /// <param name="value">true：亮 fasle：灭</param>
        /// <returns>是否执行成功</returns>
        public bool SetFourColorLightYellow(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);
            if (!WriteOutputBit(acsIo!.OutFourColorLightYellow, value)) return false;
            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置四色灯红
        /// </summary>
        /// <param name="value">true：亮 fasle：灭</param>
        /// <returns>是否执行成功</returns>
        public bool SetFourColorLightRed(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);
            if (!WriteOutputBit(acsIo!.OutFourColorLightRed, value)) return false;
            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置四色灯蓝
        /// </summary>
        /// <param name="value">true：亮 fasle：灭</param>
        /// <returns>是否执行成功</returns>
        public bool SetFourColorLightBlue(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutFourColorLightBlue, value)) return false;

            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置四色灯蜂鸣器
        /// </summary>
        /// <param name="value">true：响 fasle：不响</param>
        /// <returns>是否执行成功</returns>
        public bool SetFourColorLightBuzzer(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);
            if (!WriteOutputBit(acsIo!.OutFourColorLightBuzzer, value)) return false;
            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置安全门解锁
        /// </summary>
        /// <param name="value">true：解锁 fasle：锁紧</param>
        /// <returns>是否执行成功</returns>
        public bool SetSafeDoorUnblock(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);
            if (!WriteOutputBit(acsIo!.OutSafeDoorUnblock, value)) return false;
            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置EFEM IN 0 :STAGE Busy
        /// </summary>
        /// <param name="value">true： fasle：</param>
        /// <returns>是否执行成功</returns>
        public bool SetSTAGEBusy(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);
            if (!WriteOutputBit(acsIo!.OutSTAGEBusy, value)) return false;
            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置EFEM IN 1 :Wafer Present
        /// </summary>
        /// <param name="value">true： fasle：</param>
        /// <returns>是否执行成功</returns>
        public bool SetWaferPresent(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutWaferPresent, value)) return false;

            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置EFEM IN 2 :LL Door Open
        /// </summary>
        /// <param name="value">true：开 fasle：关</param>
        /// <returns>是否执行成功</returns>
        public bool SetLLDoorOpen(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutLLDoorOpen, value)) return false;

            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置宏观平台夹子气缸夹
        /// </summary>
        /// <param name="value">true：夹 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        public bool SetStageClipCylClip(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutStageClipCylClip, value)) return false;

            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置TTV轴错误清除
        /// </summary>
        /// <param name="value">true：清楚 fasle：停止</param>
        /// <returns>是否执行成功</returns>
        public bool SetTTVAxisErrorClear(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutTTVAxisErrorClear, value)) return false;

            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置TTV真空吸附
        /// </summary>
        /// <param name="value">true：吸附 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        public bool SetTTVVacuoAttach(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);

            if (!WriteOutputBit(acsIo!.OutTTVVacuoAttach, value)) return false;

            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        #endregion

        #region 获取输入信号

        /// <summary>
        /// 获取设备安全急停
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetDeviceSafeEMG()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            //var str = Utils.TryFindResource("StartStr", "Start");
            //LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", logModule);

            bool value = ReadInputBit(acsIo!.InDeviceSafeEMG) == 1;
            //LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} End Value:{value}", logModule);
            return value;

        }
        /// <summary>
        /// 获取设备安全门
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetDeviceSafeDoor()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            //var str = Utils.TryFindResource("StartStr", "Start");
            //LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", logModule);

            bool value = ReadInputBit(acsIo!.InDeviceSafeDoor) == 1;
            //LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} End Value:{value}", logModule);
            return value;

        }
        /// <summary>
        /// 获取8寸吸附真空
        /// </summary>
        /// <returns>信号状态</returns>
        public bool Get8InchAttachVacuo()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);

            int value = ReadInputBit(acsIo!.In8InchAttachVacuo);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;

        }
        /// <summary>
        /// 获取12寸吸附真空
        /// </summary>
        /// <returns>信号状态</returns>
        public bool Get12InchAttachVacuo()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);

            int value = ReadInputBit(acsIo!.In12InchAttachVacuo);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;
        }
        /// <summary>
        /// 获取顶ping吸附真空
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetTopPinAttachVacuo()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);

            int value = ReadInputBit(acsIo!.InTopPinAttachVacuo);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;

        }
        /// <summary>
        /// 获取8寸在位感应
        /// </summary>
        /// <returns>信号状态</returns>
        public bool Get8InchReignSense()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);

            int value = ReadInputBit(acsIo!.In8InchReignSense);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;

        }
        /// <summary>
        /// 获取12寸在位感应
        /// </summary>
        /// <returns>信号状态</returns>
        public bool Get12InchReignSense()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);

            int value = ReadInputBit(acsIo!.In12InchReignSense);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;
        }
        /// <summary>
        /// 获取顶ping气缸上到位
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetTopPinCylUpArrive()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);

            int value = ReadInputBit(acsIo!.InTopPinCylUpArrive);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;

        }
        /// <summary>
        /// 获取顶ping气缸下到位
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetTopPinCylDownArrive()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);

            int value = ReadInputBit(acsIo!.InTopPinCylDownArrive);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;

        }
        /// <summary>
        /// 获取大流量模块气缸伸到位
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetBigFlowModuleCylOutArrive()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);

            int value = ReadInputBit(acsIo!.InBigFlowModuleCylOutArrive);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;
        }

        /// <summary>
        /// 获取大流量模块气缸缩到位
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetBigFlowModuleCylBackArrive()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);

            int value = ReadInputBit(acsIo!.InBigFlowModuleCylBackArrive);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;

        }
        /// <summary>
        /// 获取大流量模块锁紧到位
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetBigFlowModuleLockArrive()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);

            int value = ReadInputBit(acsIo!.InBigFlowModuleLockArrive);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;
        }
        /// <summary>
        /// 获取大流量模块松开到位
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetBigFlowModuleReleaseArrive()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);
            int value = ReadInputBit(acsIo!.InBigFlowModuleReleaseArrive);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;

        }
        /// <summary>
        /// 获取大流量真空吸附到位
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetBigFlowVacuoAttachArrive()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);
            int value = ReadInputBit(acsIo!.InBigFlowVacuoAttachArrive);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;

        }
        /// <summary>
        /// 获取离子风棒异常
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetIonWindAbnormal()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);
            int value = ReadInputBit(acsIo!.InIonWindAbnormal);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;
        }
        /// <summary>
        /// 获取气源正压表
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetAirSourcePlus()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);
            int value = ReadInputBit(acsIo!.InAirSourcePlus);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;

        }
        /// <summary>
        /// 获取气源负压表
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetAirSourceMinus()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);
            int value = ReadInputBit(acsIo!.InAirSourceMinus);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;
        }
        /// <summary>
        /// 获取气浮台气压表
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetAirStageAirPress()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);
            int value = ReadInputBit(acsIo!.InAirStageAirPress);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;

        }
        /// <summary>
        /// 获取STAGE IN0 :Robot AM Retract
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetRobotAMRetract()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);
            int value = ReadInputBit(acsIo!.InRobotAMRetract);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;

        }
        /// <summary>
        /// 获取TTV晶圆在位感应
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetTTVWaferReignSense()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);
            int value = ReadInputBit(acsIo!.InTTVWaferReignSense);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;
        }
        /// <summary>
        /// 获取TTV真空吸附到位
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetTTVVacuoAttachArrive()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);
            int value = ReadInputBit(acsIo!.InTTVVacuoAttachArrive);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;

        }
        /// <summary>
        /// 获取微观左门1打开
        /// </summary>
        /// <returns>信号状态</returns>
        public bool GetMicroLeftDoor1Open()
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str}", logModule);
            int value = ReadInputBit(acsIo!.InMicroLeftDoor1Open);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;
        }

        #endregion

        #region 功能按钮
        /// <summary>
        /// 设置8寸晶圆吸附，含气缸动作
        /// </summary>
        /// <returns></returns>
        public bool SetAttachWafer_8Inch()
        {
            bool result = false;
            result = SetExtendFlowCylinder(true);
            if (result)
                result = SetBigFlowVacuoAttach(true);
            Thread.Sleep(500);
            if (result)
                result = SetAttachVacuoFor8Inch(true);
            
            if (result)
                result = SetBigFlowVacuoAttach(false);
            //if (result)
            //    result = SetBigFlowModuleRelease(true);
            Thread.Sleep(500);
            if (result)
                result = SetExtendFlowCylinder(false);
            if (result)
                result = SetBigFlowModuleRelease(false);
            LogService.Instance.Info($"SetAttachWafer_8Inch End {result}", logModule);
            return result;
        }
        /// <summary>
        /// 设置12寸晶圆吸附，含气缸动作
        /// </summary>
        /// <returns></returns>
        public bool SetAttachWafer_12Inch()
        {
            bool result = false;
            result = SetExtendFlowCylinder(true);
            if (result)
                result = SetBigFlowVacuoAttach(true);
            Thread.Sleep(500);
            if (result)
                result = SetAttachVacuoFor8Inch(true);
            if (result)
                result = SetAttachVacuoFor12Inch(true);
            if (result)
                result = SetBigFlowVacuoAttach(false);
            //if (result)
            //    result = SetBigFlowModuleRelease(true);
            Thread.Sleep(500);
            if (result)
                result = SetExtendFlowCylinder(false);
            if (result)
                result = SetBigFlowModuleRelease(false);
            LogService.Instance.Info($"SetAttachWafer_12Inch End {result}", logModule);
            return result;

        }
        /// <summary>
        /// 关掉12存晶圆吸附的真空
        /// </summary>
        /// <returns></returns>
        public bool SetDetachWafer_12Inch()
        {
            if (!SetAttachVacuoFor8Inch(false)) return false;
            if (!SetAttachVacuoFor12Inch(false)) return false;
            return true;
        }

        #endregion

    }
}
