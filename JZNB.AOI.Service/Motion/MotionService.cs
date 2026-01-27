using ACS.SPiiPlusNET;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Base;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.Motion;
using JZNB.AOI.NavContainer;
using log4net.Core;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using OpenCvSharp;
using SharpVectors.Dom.Css;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;
using System.Windows.Documents;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace JZNB.AOI.Service.Motion
{
    public class MotionService : IMotionService
    {
        private Api Channel { get; set; } = new Api();
        private bool IsPoiToPoi = true;
        private string logModule = "Motion";
        private IOInfo iOInfo = new IOInfo();

        public event Action<bool>? IOSafetyEvent;

        public MotionAxis? AxisX { get; set; }
        public MotionAxis? AxisY { get; set; }
        public MotionAxis? AxisY2 { get; set; }
        public MotionAxis? AxisZ { get; set; }
        public MotionAxis? AxisR { get; set; }


        /// <summary>
        /// 连接以后再设置这个可以更新每个轴的IsConnected
        /// </summary>
        /// <param name="axisX"></param>
        /// <param name="axisY1"></param>
        /// <param name="axisZ"></param>
        /// <param name="axisR"></param>
        public void SetAllAxises(MotionAxis axisX, MotionAxis axisY1, MotionAxis axisY2, MotionAxis axisZ, MotionAxis axisR)
        {
            AxisX = axisX;
            AxisY = axisY1;
            AxisY2 = axisY2;
            AxisZ = axisZ;
            AxisR = axisR;
            AxisX.Channel = Channel;
            AxisY.Channel = Channel;
            AxisY2.Channel = Channel;
            AxisZ.Channel = Channel;
            AxisR.Channel = Channel;
            AxisX.IsConnected = IsConnected;
            AxisY.IsConnected = IsConnected;
            AxisY2.IsConnected = IsConnected;
            AxisZ.IsConnected = IsConnected;
            AxisR.IsConnected = IsConnected;
        }

        public bool IsConnected => Channel.IsConnected;

        public bool Connect(string ip, int port)
        {
            try
            {
                if (IsConnected) return true;
                //if (string.IsNullOrEmpty(strIp)) return false;
                int Protocol;
                if (IsPoiToPoi)             //  Point to Point
                    Protocol = (int)EthernetCommOption.ACSC_SOCKET_DGRAM_PORT;
                else
                    Protocol = (int)EthernetCommOption.ACSC_SOCKET_STREAM_PORT;

                //Channel.OpenCommEthernet(ip, Protocol);
                Channel.OpenCommSimulator(); //模拟通讯
                ClosePEGAndLocationMapping();
                IOSafetyCheck();
                return Channel.IsConnected;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn("ACS通讯异常" + ex.Message);
                return false;
            }
        }

        public void Disconnect()
        {
            if (IsConnected)
            {
                Channel.CloseMessageBuffer();
                Channel.CloseComm();
            }
        }
        public bool GoToPosition(Position pos)
        {
            try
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
                if (!AxisR!.MoveAbsolute(pos.Theta))
                {
                    return false;
                }
                return true;
            }
            catch (Exception)
            {
                StopAllAxises();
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
                StopAllAxises();
                return false;
            }
        }
        /// <summary>
        /// 多轴绝对运动2D
        /// </summary>
        /// <param name="pos">按照点位类型</param>
        /// <returns></returns>
        public bool AxesAbsMove2D(Position2D pos)
        {
            try
            {
                if (!IsConnected)
                    return false;
                if (!CheckAxisSoftLimit(eAxisName.X.ToString(), pos.X)) return false;
                if (!CheckAxisSoftLimit(eAxisName.Y.ToString(), pos.Y)) return false;

                LogService.Instance.Info($"AxesAbsMove2D Start,Target Position X:{pos.X} Y:{pos.Y}", logModule);
                double distanceX = Math.Abs(pos.X - AxisX!.GetPosition());
                double distanceY = Math.Abs(pos.Y - AxisY!.GetPosition());
                Axis[] arry = new Axis[] { AxisX!.Axis, AxisY!.Axis, Axis.ACSC_NONE };
                double[] tarPos = new double[] { pos.X, pos.Y };
                Channel.ToPointM(MotionFlags.ACSC_NONE, arry, tarPos);
                Channel.EndSequenceM(arry);
                AxisX.WaitMotion(AxisX.GetRuningTime(distanceX));
                AxisY.WaitMotion(AxisY.GetRuningTime(distanceX));
                LogService.Instance.Info($"AxesAbsMove2D End", logModule);
                return true;

            }
            catch (Exception ex)
            {
                StopAllAxises();
                LogService.Instance.Warn("2D轴绝对运动失败" + ex.Message, logModule);
                return false;

            }

        }
        /// <summary>
        /// 多轴绝对运动3D
        /// </summary>
        /// <param name="pos">按照点位类型</param>
        /// <returns></returns>
        public bool AxesAbsMove3D(Position3D pos)
        {
            try
            {
                if (!IsConnected)
                    return false;
                if (!CheckAxisSoftLimit(eAxisName.X.ToString(), pos.X)) return false;
                if (!CheckAxisSoftLimit(eAxisName.Y.ToString(), pos.Y)) return false;
                if (!CheckAxisSoftLimit(eAxisName.Z.ToString(), pos.Z)) return false;

                LogService.Instance.Info($"AxesAbsMove3D Start,Target Position X:{pos.X} Y:{pos.Y} Z:{pos.Z}", logModule);
                double distanceX = Math.Abs(pos.X - AxisX!.GetPosition());
                double distanceY = Math.Abs(pos.Y - AxisY!.GetPosition());
                double distanceZ = Math.Abs(pos.Z - AxisZ!.GetPosition());
                Axis[] arry = new Axis[] { AxisX!.Axis, AxisY!.Axis, AxisZ!.Axis, Axis.ACSC_NONE };
                double[] tarPos = new double[] { pos.X, pos.Y, pos.Z };
                Channel.ToPointM(MotionFlags.ACSC_NONE, arry, tarPos);
                Channel.EndSequenceM(arry);

                AxisX.WaitMotion(AxisX.GetRuningTime(distanceX));
                AxisY.WaitMotion(AxisY.GetRuningTime(distanceY));
                AxisZ!.WaitMotion(AxisZ.GetRuningTime(distanceZ));
                LogService.Instance.Info($"AxesAbsMove3D End", logModule);
                return true;

            }
            catch (Exception ex)
            {
                StopAllAxises();
                LogService.Instance.Warn("3D轴绝对运动失败" + ex.Message, logModule);
                return false;

            }

        }
        /// <summary>
        /// 多轴绝对运动 ALL
        /// </summary>
        /// <param name="pos">按照点位类型</param>
        /// <returns></returns>
        public bool AxesAbsMoveAll(Position pos)
        {
            try
            {
                if (!IsConnected)
                    return false;
                if (!CheckAxisSoftLimit(eAxisName.X.ToString(), pos.X)) return false;
                if (!CheckAxisSoftLimit(eAxisName.Y.ToString(), pos.Y)) return false;
                if (!CheckAxisSoftLimit(eAxisName.Z.ToString(), pos.Z)) return false;
                if (!CheckAxisSoftLimit(eAxisName.R.ToString(), pos.Theta)) return false;

                LogService.Instance.Info($"AxesAbsMoveAll Start,Target Position X:{pos.X} Y:{pos.Y} Z:{pos.Z} R:{pos.Theta}", logModule);
                double distanceX = Math.Abs(pos.X - AxisX!.GetPosition());
                double distanceY = Math.Abs(pos.Y - AxisY!.GetPosition());
                double distanceZ = Math.Abs(pos.Z - AxisZ!.GetPosition());
                double distanceR = Math.Abs(pos.Theta - AxisR!.GetPosition());

                Axis[] arry = new Axis[] { AxisX!.Axis, AxisY!.Axis, AxisZ!.Axis, AxisR!.Axis, Axis.ACSC_NONE };
                double[] tarPos = new double[] { pos.X, pos.Y, pos.Z, pos.Theta };

                Channel.ToPointM(MotionFlags.ACSC_NONE, arry, tarPos);
                Channel.EndSequenceM(arry);
                AxisX.WaitMotion(AxisX.GetRuningTime(distanceX));
                AxisY.WaitMotion(AxisY.GetRuningTime(distanceY));
                AxisZ!.WaitMotion(AxisZ.GetRuningTime(distanceZ));
                AxisR!.WaitMotion(AxisR.GetRuningTime(distanceR));
                LogService.Instance.Info($"AxesAbsMoveAll End", logModule);
                return true;

            }
            catch (Exception ex)
            {
                LogService.Instance.Warn("全轴绝对运动失败" + ex.Message, logModule);
                StopAllAxises();
                return false;

            }

        }

        /// <summary>
        /// 插补运动 XZ平面
        /// </summary>
        /// <param name="pointX">X轴点位集合</param>
        /// <param name="pointZ">Z轴点位集合</param>
        /// <returns></returns>
        public bool InterpolationMoveDirX(List<List<Position3D>> position3Ds)
        {
            try
            {
                if (!IsConnected)
                    return false;
                LogService.Instance.Info($"InterpolationMoveXZ Start", logModule);
                int rowNum = 1;
                foreach (var position3D in position3Ds)
                {
                    LogService.Instance.Info($"Start Row{rowNum++}", logModule);
                    List<double> pointX;
                    List<double> pointY;
                    List<double> pointZ;

                    int tiggerCount = 200;

                    pointX = position3D.Select(a => a.X).ToList();
                    pointY = position3D.Select(a => a.Y).ToList();
                    pointZ = position3D.Select(a => a.Z).ToList();
                    bool dir = pointX[0] < pointX[1]; //true:正方向运行  false:负方向运行
                                                      //运动到开始点
                    Position3D start = new Position3D(pointX[0] + (dir ? -1 : 1), pointY[0], pointZ[0]);
                    AxesAbsMove3D(start);
                    Thread.Sleep(50);

                    //补满数组
                    if (pointX.Count < tiggerCount)
                    {
                        int needCount = tiggerCount - pointX.Count;

                        var lastZ = pointZ.LastOrDefault();
                        var lastX = pointX.LastOrDefault();
                        var lastY = pointY.LastOrDefault();
                        pointZ.AddRange(Enumerable.Repeat(lastZ, needCount));
                        pointX.AddRange(Enumerable.Repeat(lastX, needCount));
                        pointY.AddRange(Enumerable.Repeat(lastY, needCount));
                    }

                    var Array_X_Pos = pointX.Select(x => (float)x).ToArray();
                    var Array_XZ_Comp = pointZ.Select(x => (float)x).ToArray();
                    var Array_XY_Comp = pointY.Select(x => (float)x).ToArray();
                    Channel.RunBuffer(ProgramBuffer.ACSC_BUFFER_6, null);
                    Thread.Sleep(50);
                    Channel.WriteVariable(Array_X_Pos, "TrigArrX");
                    Channel.WriteVariable(Array_XZ_Comp, "Array_XZ_Comp");
                    Channel.WriteVariable(Array_XY_Comp, "Array_XY_Comp");
                    Channel.WriteVariable((float)pointX.Count, "TriggCountX");
                    Channel.WriteVariable(Array_X_Pos, "Array_X_Pos");
                    //Channel.WriteVariable((float)baseXZ, "Base_XZ");
                    // Channel.WriteVariable((float)increamentXZ, "Increament_XZ");
                    Channel.WriteVariable((float)0, "Y_COM");
                    Channel.WriteVariable((float)1, "X_COM");
                    Thread.Sleep(50);
                    //X轴运动到飞拍的终点
                    AxisX.MoveAbsolute(pointX.LastOrDefault() + (dir ? 1 : -1));
                    Thread.Sleep(10);
                    //关闭PEG功能和XZ的位置映射关系
                    ClosePEGAndLocationMapping();
                }


                LogService.Instance.Info("插补运动XZ平面完成", logModule);
                return true;
            }
            catch (Exception ex)
            {
                ClosePEGAndLocationMapping();
                StopAllAxises();
                LogService.Instance.Info("插补运动XZ平面失败" + ex.Message, logModule);
                return false;
            }

        }

        /// <summary>
        /// 插补运动 YZ平面
        /// </summary>
        /// <param name="pointY">X轴点位集合</param>
        /// <param name="pointZ">Z轴点位集合</param>
        /// <returns></returns>
        public bool InterpolationMoveDirY(List<List<Position3D>> position3Ds)
        {
            try
            {
                if (!IsConnected)
                    return false;
                LogService.Instance.Info($"InterpolationMoveYZ Start", logModule);
                int colNum = 1;
                foreach (var position3D in position3Ds)
                {
                    LogService.Instance.Info($"Start Row{colNum++}", logModule);
                    List<double> pointX;
                    List<double> pointY;
                    List<double> pointZ;

                    int tiggerCount = 200;

                    pointX = position3D.Select(a => a.X).ToList();
                    pointY = position3D.Select(a => a.Y).ToList();
                    pointZ = position3D.Select(a => a.Z).ToList();
                    bool dir = pointY[0] < pointY[1]; //true:正方向运行  false:负方向运行
                                                      //运动到开始点
                    Position3D start = new Position3D(pointX[0], pointY[0] + (dir ? -1 : 1), pointZ[0]);
                    AxesAbsMove3D(start);
                    Thread.Sleep(50);
                    //补满99个
                    if (pointY.Count < tiggerCount)
                    {
                        int needCount = tiggerCount - pointY.Count;
                        var lastZ = pointZ.LastOrDefault();
                        var lastX = pointX.LastOrDefault();
                        var lastY = pointY.LastOrDefault();
                        pointZ.AddRange(Enumerable.Repeat(lastZ, needCount));
                        pointX.AddRange(Enumerable.Repeat(lastX, needCount));
                        pointY.AddRange(Enumerable.Repeat(lastY, needCount));
                    }
                    var Array_Y_Pos = pointY.Select(x => (float)x).ToArray();
                    var Array_YZ_Comp = pointZ.Select(x => (float)x).ToArray();
                    var Array_YX_Comp = pointX.Select(x => (float)x).ToArray();
                    Channel.RunBuffer(ProgramBuffer.ACSC_BUFFER_7, null);
                    Channel.WriteVariable(Array_Y_Pos, "TrigArrY");
                    Channel.WriteVariable(Array_Y_Pos, "Array_Y_Pos");
                    Channel.WriteVariable(Array_YZ_Comp, "Array_YZ_Comp");
                    Channel.WriteVariable(Array_YX_Comp, "Array_YX_Comp");
                    Thread.Sleep(50);
                    Channel.WriteVariable((float)pointY.Count, "TriggCountY");
                    Channel.WriteVariable((float)1, "Y_COM");
                    Channel.WriteVariable((float)0, "X_COM");

                    //X轴运动到飞拍的终点
                    AxisY.MoveAbsolute(pointY.LastOrDefault() + (dir ? 1 : -1));
                    Thread.Sleep(10);
                    //关闭PEG功能和XZ的位置映射关系
                    ClosePEGAndLocationMapping();
                }
                LogService.Instance.Info("插补运动YZ平面完成", logModule);
                return true;
            }
            catch (Exception ex)
            {
                ClosePEGAndLocationMapping();
                StopAllAxises();
                LogService.Instance.Info("插补运动YZ平面失败" + ex.Message, logModule);
                return false;
            }

        }

        /// <summary>
        /// 关闭PEG功能和位置映射关系
        /// </summary>
        /// <returns></returns>
        public bool ClosePEGAndLocationMapping()
        {
            try
            {
                if (!IsConnected)
                    return false;
                Channel.RunBuffer(ProgramBuffer.ACSC_BUFFER_8, null);
                LogService.Instance.Info("关闭PEG功能完成", logModule);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Info("关闭PEG功能失败" + ex.Message, logModule);
                return false;
            }
        }

        /// <summary>
        /// 轴软极限检查
        /// </summary>
        /// <param name="axisName">轴名</param>
        /// <param name="targetPosition">目标位置</param>
        /// <returns></returns>
        private bool CheckAxisSoftLimit(string axisName, double targetPosition)
        {
            AxisInfo axisInfo = GlobalData.AxisInfos.FirstOrDefault(eAxisName => eAxisName.AxisName == axisName)!;
            double positiveSoftLimit = axisInfo.PositiveSoftLimit;
            double negativeSoftLimit = axisInfo.NegativeSoftLimit;
            if (targetPosition > positiveSoftLimit || targetPosition < negativeSoftLimit)
            {
                LogService.Instance.Warn($"{axisName}轴运动越界，目标位置：{targetPosition}，软极限范围：[{negativeSoftLimit}, {positiveSoftLimit}]", "MotionSafetyController");
                return false;
            }
            return true;
        }

        private void StopAllAxises()
        {
            if (!IsConnected)
                return;
            AxisX!.Stop();
            AxisY!.Stop();
            AxisZ!.Stop();
            AxisR!.Stop();
        }


        #region IO操作
        public int ReadInputBit(int nCardID, int nBit)
        {
            if (!IsConnected) return 0;
            try
            {
                string variableName = $"IP{nCardID}";
                object result = Channel.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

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
                LogService.Instance.Warn($"读IO输出OP{nCardID}.{nBit}失败: {ex.Message}", logModule);
                return false;
            }
        }
        public int ReadAllInputBit(int nCardID)
        {
            if (!IsConnected || !GlobalData.CommonConfig.CheckDeviceIOEnable) return 0;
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
                return -999;
            }
        }

        public int ReadAllOutputBit(int nCardID)
        {
            if (!IsConnected || !GlobalData.CommonConfig.CheckDeviceIOEnable) return 0;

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
                return -999;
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
                LogService.Instance.Warn($"写IO输出OP{nCardID}失败", logModule);
                return false;
            }
        }

        private bool GetIoInfo(string ioInfo, out int card, out int bit)
        {
            card = 0; bit = 0;
            try
            {
                if (ioInfo.Length < 3) return false;
                string info = ioInfo.Substring(2);
                card = Convert.ToInt32(info.Split('.')[0]);
                bit = Convert.ToInt32(info.Split('.')[1]);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"获取IO:{ioInfo}信息失败: {ex.Message}", logModule);
                return false;
            }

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
                if (!IsConnected)
                    return false;
                int curValue;
                if (!GetIoInfo(ioInfo, out int card, out int bit)) return false;
                int tick = Environment.TickCount;
                do
                {
                    curValue = ReadInputBit(card, bit);
                    bool isArrive = (curValue == 1) == value;
                    if (isArrive) return true;
                    Thread.Sleep(50);
                }
                while (Environment.TickCount < timeout);
                LogService.Instance.Warn($"等待IO:{ioInfo}信号失败,当前值{curValue} 目标值{value}", logModule);
                return false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"等待IO:{ioInfo}信号为{value}失败: {ex.Message}", logModule);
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
            if (!GetIoInfo(iOInfo.OTopPinCylUp, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!GetIoInfo(iOInfo.OTopPinCylDown, out card, out bit)) return false;
            if (!WriteOutputBit(card, bit, !value)) return false;
            if (!WaitIoArrive(iOInfo.ITopPinCylUpArrive, value)) return false;
            if (!WaitIoArrive(iOInfo.ITopPinCylDownArrive, !value)) return false;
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
            if (!GetIoInfo(iOInfo.OBigFlowModuleCylOut, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!GetIoInfo(iOInfo.OBigFlowModuleCylBack, out card, out bit)) return false;
            if (!WriteOutputBit(card, bit, !value)) return false;
            if (!WaitIoArrive(iOInfo.IBigFlowModuleCylOutArrive, value)) return false;
            if (!WaitIoArrive(iOInfo.IBigFlowModuleCylBackArrive, !value)) return false;
            LogService.Instance.Info($"{strName} End Succeed", logModule);
            return true;
        }
        /// <summary>
        /// 设置大流量模块锁
        /// </summary>
        /// <param name="value">true：锁紧 fasle：松开</param>
        /// <returns>是否执行成功</returns>
        public bool SetLockFlowModule(bool value)
        {
            if (!IsConnected) return false;
            string strName = MethodBase.GetCurrentMethod()!.Name;
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{strName} {str} Value:{value}", logModule);
            if (!GetIoInfo(iOInfo.OBigFlowModuleLock, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!GetIoInfo(iOInfo.OBigFlowModuleRelease, out card, out bit)) return false;
            if (!WriteOutputBit(card, bit, !value)) return false;
            if (!WaitIoArrive(iOInfo.IBigFlowModuleLockArrive, value)) return false;
            if (!WaitIoArrive(iOInfo.IBigFlowModuleReleaseArrive, !value)) return false;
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
            if (!GetIoInfo(iOInfo.O8InchVacuoAttach, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I8InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.O12InchVacuoAttach, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I12InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OTopPinVacuoAttach, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I8InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OBigFlowVacuoAttach, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I12InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OIRLightSource, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I8InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OVisibleLightSource, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I12InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OXYAxisFlyToggled, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I8InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OCameraFlyOrFixedToggled, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I12InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OCameraFixedTigger, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I8InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OFourColorLightGreen, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I12InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OFourColorLightYellow, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I8InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OFourColorLightRed, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I12InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OFourColorLightBlue, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I8InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OFourColorLightBuzzer, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I12InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OSafeDoorUnblock, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I8InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OSTAGEBusy, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I12InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OWaferPresent, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I8InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OLLDoorOpen, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I12InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OStageClipCylClip, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I8InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OTTVAxisErrorClear, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I12InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.OTTVVacuoAttach, out int card, out int bit)) return false;
            if (!WriteOutputBit(card, bit, value)) return false;
            if (!WaitIoArrive(iOInfo.I12InchAttachVacuo, value)) return false;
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
            if (!GetIoInfo(iOInfo.IDeviceSafeEMG, out int card, out int bit)) return false;
            bool value = ReadInputBit(card, bit) == 1;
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
            if (!GetIoInfo(iOInfo.IDeviceSafeDoor, out int card, out int bit)) return false;
            bool value = ReadInputBit(card, bit) == 1;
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
            if (!GetIoInfo(iOInfo.I8InchAttachVacuo, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.I12InchAttachVacuo, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.ITopPinAttachVacuo, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.I8InchReignSense, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.I12InchReignSense, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.ITopPinCylUpArrive, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.ITopPinCylDownArrive, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.IBigFlowModuleCylOutArrive, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.IBigFlowModuleCylBackArrive, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.IBigFlowModuleLockArrive, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.IBigFlowModuleReleaseArrive, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.IBigFlowVacuoAttachArrive, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.IIonWindAbnormal, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.IAirSourcePlus, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.IAirSourceMinus, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.IAirStageAirPress, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.IRobotAMRetract, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.ITTVWaferReignSense, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.ITTVVacuoAttachArrive, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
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
            if (!GetIoInfo(iOInfo.IMicroLeftDoor1Open, out int card, out int bit)) return false;
            int value = ReadInputBit(card, bit);
            LogService.Instance.Info($"{strName} End Value:{value}", logModule);
            return value == 1;
        }

        #endregion
    }
}
