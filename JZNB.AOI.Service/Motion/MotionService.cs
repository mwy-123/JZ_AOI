using ACS.SPiiPlusNET;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.Motion;
using log4net.Core;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Windows;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace JZNB.AOI.Service.Motion
{
    public class MotionService : IMotionService
    {
        private Api Channel { get; set; } = new Api();
        private bool IsPoiToPoi = true;
        private string logModule = "Motion";
        private IOInfo iOInfo = new IOInfo();

        public MotionAxis? AxisX { get; set; }
        public MotionAxis? AxisY { get; set; }
        public MotionAxis? AxisZ { get; set; }
        public MotionAxis? AxisR { get; set; }

        /// <summary>
        /// 连接以后再设置这个可以更新每个轴的IsConnected
        /// </summary>
        /// <param name="axisX"></param>
        /// <param name="axisY"></param>
        /// <param name="axisZ"></param>
        /// <param name="axisR"></param>
        public void SetAllAxises(MotionAxis axisX, MotionAxis axisY, MotionAxis axisZ, MotionAxis axisR)
        {
            AxisX = axisX;
            AxisY = axisY;
            AxisZ = axisZ;
            AxisR = axisR;
            AxisX.Channel = Channel;
            AxisY.Channel = Channel;
            AxisZ.Channel = Channel;
            AxisR.Channel = Channel;
            AxisX.IsConnected = IsConnected;
            AxisY.IsConnected = IsConnected;
            AxisZ.IsConnected = IsConnected;
            AxisR.IsConnected = IsConnected;
        }

        public bool IsConnected => Channel.IsConnected;


        public bool Connect(string ip, int port)
        {
            if (IsConnected) return true;
            //if (string.IsNullOrEmpty(strIp)) return false;
            int Protocol;
            if (IsPoiToPoi)             //  Point to Point
                Protocol = (int)EthernetCommOption.ACSC_SOCKET_DGRAM_PORT;
            else
                Protocol = (int)EthernetCommOption.ACSC_SOCKET_STREAM_PORT;

            //Channel.OpenCommEthernet(strIp, Protocol);
            Channel.OpenCommSimulator(); //模拟通讯
            return Channel.IsConnected;
        }

        public void Disconnect()
        {
            if (IsConnected)
            {
                Channel.CloseMessageBuffer();
                Channel.CloseComm();
            }
        }
        public bool GoToPosition(PositionInfo pos)
        {

            if (!AxisZ!.MoveAbsolute(pos.Z))
            {
                return false;
            }
            if (!AxisX!.MoveAbsolute(pos.X))
            {
                return false;
            }
            if (!AxisY!.MoveAbsolute(pos.Y))
            {
                return false;
            }
            if (!AxisR!.MoveAbsolute(pos.R))
            {
                return false;
            }
            return true;
        }
        public bool HomeAllAxises()
        {
            try
            {
                if (!AxisZ!.Home())
                {
                    return false;
                }
                if (!AxisX!.Home())
                {
                    return false;
                }
                if (!AxisY!.Home())
                {
                    return false;
                }
                if (!AxisZ!.Home())
                {
                    return false;
                }
                return true;
            }
            catch
            {
                return false;
            }
        }

        public bool ReadInputBit(int nCardID, int nBit)
        {
            if (!IsConnected) return false;
            try
            {
                string variableName = $"IP{nCardID}";
                object result = Channel.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (result is int intValue)
                {
                    return (intValue >> nBit & 0x01) == 1;
                }
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"读IO输入{nBit}失败: {ex.Message}", logModule);
                throw;
            }
        }

        public bool ReadOutputBit(int nCardID, int nBit)
        {
            if (!IsConnected) return false;

            try
            {
                string variableName = $"OP{nCardID}";
                object result = Channel.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (result is int doubleValue)
                {
                    int intValue = Convert.ToInt32(doubleValue);
                    return (intValue >> nBit & 0x01) == 1;
                }
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"读IO输出{nBit}失败: {ex.Message}", logModule);
                throw;
            }
        }
        public int ReadAllInputBit(int nCardID)
        {
            if (!IsConnected) return 0;
            try
            {
                string variableName = $"IP{nCardID}";
                object result = Channel.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (result is int intValue)
                {
                    return intValue;
                }
                return 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"读IO输入卡{nCardID}失败: {ex.Message}", logModule);
                throw;
            }
        }

        public int ReadAllOutputBit(int nCardID)
        {
            if (!IsConnected) return 0;

            try
            {
                string variableName = $"OP{nCardID}";
                object result = Channel.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (result is int intValue)
                {
                    return intValue;
                }
                return 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"读IO输出卡{nCardID}失败: {ex.Message}", logModule);
                throw;
            }
        }

        public bool WriteOutputBit(int nCardID, int nBit, bool bValue)
        {
            if (!IsConnected) return false;

            try
            {
                int nValue = bValue ? 1 : 0;
                // 直接设置输出
                Channel.SetOutput(nCardID, nBit, nValue);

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
                return false;
            }
        }

        private bool GetIoInfo(string ioInfo, out int card, out int bit)
        {
            card = 0; bit = 0;
            if (ioInfo.Length < 3) return false;
            string info = ioInfo.Substring(2);
            card = Convert.ToInt32(info.Split('.')[0]);
            bit = Convert.ToInt32(info.Split('.')[1]);
            return true;
        }

        /// <summary>
        /// 等待IO 到达指定状态
        /// </summary>
        /// <param name="ioInfo"></param>
        /// <param name="value"></param>
        /// <param name="timeout"></param>
        /// <returns></returns>
        private bool WaitIoArrive(string ioInfo, bool value, int timeout = 10000)
        {
            try
            {
                if (!GetIoInfo(ioInfo, out int card, out int bit)) return false;
                int tick = Environment.TickCount;
                do
                {
                    bool isArrive = ReadInputBit(card, bit) == value;
                    if (isArrive) return true;
                    Thread.Sleep(50);
                }
                while (Environment.TickCount < tick + timeout);
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"等待IO:{ioInfo}信号为{value}失败: {ex.Message}", logModule);
                return false;
            }

        }

        /// <summary>
        /// 顶pin气缸
        /// </summary>
        /// <param name="value">true：朝上 fasle：朝下</param>
        /// <returns>是否执行成功</returns>
        public bool SetPinCylinderUp(bool value)
        {
            if (!IsConnected) return false;

            if (!GetIoInfo(iOInfo.OTopPinCylUp, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!GetIoInfo(iOInfo.OTopPinCylDown, out card, out bit)) return false;
            if (!WriteOutputBit(card, bit, !value)) return false;
            if (!WaitIoArrive(iOInfo.ITopPinCylUpArrive, value)) return false;
            if (!WaitIoArrive(iOInfo.ITopPinCylDownArrive, !value)) return false;
            return false;
        }
        /// <summary>
        /// 大流量模块气缸
        /// </summary>
        /// <param name="value">true：伸出 fasle：缩回</param>
        /// <returns>是否执行成功</returns>
        public bool ExtendFlowCylinder(bool value)
        {
            if (!IsConnected) return false;

            if (!GetIoInfo(iOInfo.OBigFlowModuleCylOut, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!GetIoInfo(iOInfo.OBigFlowModuleCylBack, out card, out bit)) return false;
            if (!WriteOutputBit(card, bit, !value)) return false;
            if (!WaitIoArrive(iOInfo.IBigFlowModuleCylOutArrive, value)) return false;
            if (!WaitIoArrive(iOInfo.IBigFlowModuleCylBackArrive, !value)) return false;
            return false;
        }
        /// <summary>
        /// 大流量模块锁
        /// </summary>
        /// <param name="value">true：锁紧 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        public bool LockFlowModule(bool value)
        {
            if (!IsConnected) return false;

            if (!GetIoInfo(iOInfo.OBigFlowModuleLock, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!GetIoInfo(iOInfo.OBigFlowModuleRelease, out card, out bit)) return false;
            if (!WriteOutputBit(card, bit, !value)) return false;
            if (!WaitIoArrive(iOInfo.IBigFlowModuleLockArrive, value)) return false;
            if (!WaitIoArrive(iOInfo.IBigFlowModuleReleaseArrive, !value)) return false;
            return false;
        }
        /// <summary>
        /// 8寸真空吸附
        /// </summary>
        /// <param name="value">true：吸附 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        public bool AttachVacuoFor8Inch(bool value)
        {
            if (!IsConnected) return false;

            if (!GetIoInfo(iOInfo.O8InchVacuoAttach, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I8InchAttachVacuo, value)) return false;
            return true;
        }
        /// <summary>
        /// 12寸真空吸附
        /// </summary>
        /// <param name="value">true：吸附 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        public bool AttachVacuoFor12Inch(bool value)
        {
            if (!IsConnected) return false;

            if (!GetIoInfo(iOInfo.O12InchVacuoAttach, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I12InchAttachVacuo, value)) return false;
            return true;
        }
    }
}
