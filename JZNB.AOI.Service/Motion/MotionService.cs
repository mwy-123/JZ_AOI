using ACS.SPiiPlusNET;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Base;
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



        public bool Connect(string ip, int port)
        {
            if (IsConnected) return true;
            //if (string.IsNullOrEmpty(strIp)) return false;
            int Protocol;
            if (IsPoiToPoi)             //  Point to Point
                Protocol = (int)EthernetCommOption.ACSC_SOCKET_DGRAM_PORT;
            else
                Protocol = (int)EthernetCommOption.ACSC_SOCKET_STREAM_PORT;

            if (GlobalData.CommonConfig.Simulation)
            {
                Channel.OpenCommSimulator(); //模拟通讯
            }
            else
            {
                Channel.OpenCommEthernet(ip, Protocol);
            }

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


        public bool ReadInputBit(int nCardID, int nBit)
        {
            if (!IsConnected) return false;
            try
            {
                string variableName = $"IP{nBit}";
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
                string variableName = $"OP{nBit}";
                object result = Channel.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (result is double doubleValue)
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
                string variableName = $"V{nCardID}";
                object currentValue = Channel.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (currentValue is double currentDouble)
                {
                    int currentInt = (int)currentDouble;
                    int mask = 1 << nBit;

                    int newValue = nValue != 0
                        ? currentInt | mask
                        : currentInt & ~mask;

                    Channel.WriteVariable((double)newValue, variableName, ProgramBuffer.ACSC_NONE);
                    return true;
                }
                return false;
            }
            catch
            {
                return false;
            }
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


    }
}
