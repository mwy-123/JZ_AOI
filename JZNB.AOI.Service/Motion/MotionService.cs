using ACS.SPiiPlusNET;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Motion;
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
        private MotionAxis? _axisX;
        private MotionAxis? _axisY;
        private MotionAxis? _axisY2;
        private MotionAxis? _axisZ;
        private MotionAxis? _axisR;
        private MotionAxis? _ttvAxisX;
        private MotionAxis? _ttvAxisR;

        public event Action<bool>? IOSafetyEvent;

        public MotionAxis? AxisX
        {
            get => _axisX ??= new MotionAxis();
            set => _axisX = value;
        }

        public MotionAxis? AxisY
        {
            get => _axisY ??= new MotionAxis();
            set => _axisY = value;
        }
        public MotionAxis? AxisY2
        {
            get => _axisY2 ??= new MotionAxis();
            set => _axisY2 = value;
        }
        public MotionAxis? AxisZ
        {
            get => _axisZ ??= new MotionAxis();
            set => _axisZ = value;
        }
        public MotionAxis? AxisR
        {
            get => _axisR ??= new MotionAxis();
            set => _axisR = value;
        }

        public MotionAxis? TTVAxisX
        {
            get => _ttvAxisX ??= new MotionAxis();
            set => _ttvAxisX = value;
        }
        public MotionAxis? TTVAxisR
        {
            get => _ttvAxisR ??= new MotionAxis();
            set => _ttvAxisR = value;
        }

        public IoControl? IoControl { get; set; }


        /// <summary>
        /// 连接以后再设置这个可以更新每个轴的IsConnected
        /// </summary>
        /// <param name="axisX"></param>
        /// <param name="axisY1"></param>
        /// <param name="axisZ"></param>
        /// <param name="axisR"></param>
        public void SetAllAxises()
        {
            if (!IsConnected) return;
            List<MotionAxis> Axises = new List<MotionAxis>();
            foreach (var Axis in Enum.GetNames(typeof(eAxisName)))
            {
                var temp = GlobalData.AxisInfos.FirstOrDefault(m => m.AxisName == Axis);
                if (temp == null)
                {
                    LogService.Instance.Error($"Can not find axis {Axis} infomation");
                    continue;
                }
                var axis = new MotionAxis(temp.AxisNumber, temp.HomeBufferIndex, temp.AxisName, Channel, IsConnected);
                Axises.Add(axis);
            }

            AxisX = Axises.FirstOrDefault(a => a.AxisName == eAxisName.Stage_X.ToString());
            AxisY = Axises.FirstOrDefault(a => a.AxisName == eAxisName.Stage_Y.ToString());
            AxisY2 = Axises.FirstOrDefault(a => a.AxisName == eAxisName.Stage_Y2.ToString());
            AxisZ = Axises.FirstOrDefault(a => a.AxisName == eAxisName.Stage_Z.ToString());
            AxisR = Axises.FirstOrDefault(a => a.AxisName == eAxisName.Stage_R.ToString());
            TTVAxisX = Axises.FirstOrDefault(a => a.AxisName == eAxisName.TTV_X.ToString());
            TTVAxisR = Axises.FirstOrDefault(a => a.AxisName == eAxisName.TTV_R.ToString());

        }

        public bool IsConnected => Channel.IsConnected;

        public bool Connect(string ip, int port)
        {
            try
            {
                if (!GlobalData.CommonConfig.ACSEnable) return true;
                if (IsConnected) return true;
                //if (string.IsNullOrEmpty(strIp)) return false;
                int Protocol;
                if (IsPoiToPoi)             //  Point to Point
                    Protocol = (int)EthernetCommOption.ACSC_SOCKET_DGRAM_PORT;
                else
                    Protocol = (int)EthernetCommOption.ACSC_SOCKET_STREAM_PORT;
                Thread.Sleep(500);
                //Channel.OpenCommEthernet(ip, Protocol);
                Channel.OpenCommSimulator(); //模拟通讯
                ClosePEGAndLocationMapping();
                IoControl = new IoControl(Channel);

                return Channel.IsConnected;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error("ACS通讯异常" + ex.Message);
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

        /// <summary>
        /// 获取XY的机械坐标位置
        /// </summary>
        /// <returns></returns>
        public Position2D GetXYStagePos()
        {
            Position2D currentPos = new();
            currentPos.X = AxisX!.GetPosition();
            currentPos.Y = AxisY!.GetPosition();
            return currentPos;
        }

        /// <summary>
        /// 获取XYZ的机械坐标位置
        /// </summary>
        /// <returns></returns>
        public Position3D GetXYZStagePos()
        {
            Position3D currentPos = new();
            currentPos.X = AxisX!.GetPosition();
            currentPos.Y = AxisY!.GetPosition();
            currentPos.Z = AxisZ!.GetPosition();
            return currentPos;
        }

        /// <summary>
        /// 获取XYZR 的机械坐标位置
        /// </summary>
        /// <returns></returns>
        public Position GetXYZRStagePos()
        {
            Position currentPos = new();
            currentPos.X = AxisX!.GetPosition();
            currentPos.Y = AxisY!.GetPosition();
            currentPos.Z = AxisZ!.GetPosition();
            currentPos.Theta = AxisR!.GetPosition();
            return currentPos;
        }
        public bool HomeAllAxises()
        {
            try
            {
                if (!AxisZ!.Home())
                {
                    return false;
                }
                if (!AxisY!.Home())
                {
                    return false;
                }
                if (!AxisX!.Home())
                {
                    return false;
                }
                if (!AxisR!.Home())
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
                if (!GlobalData.CommonConfig.ACSEnable) return true;
                if (!IsConnected)
                    return false;

                if (pos == null || double.IsNaN(pos.X) || double.IsNaN(pos.Y))
                {
                    LogService.Instance.Error($"AxesAbsMove2D Error,Target Position Stage_X:{pos?.X} Stage_Y:{pos?.Y}", logModule);
                    return false;
                }

                if (!CheckAxisSoftLimit(eAxisName.Stage_X.ToString(), pos.X)) return false;
                if (!CheckAxisSoftLimit(eAxisName.Stage_Y.ToString(), pos.Y)) return false;
                if (!CheckTopPinCylinder()) return false;

                LogService.Instance.Info($"AxesAbsMove2D Start,Target Position Stage_X:{pos.X} Stage_Y:{pos.Y}", logModule);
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
                if (!GlobalData.CommonConfig.ACSEnable) return true;
                if (!IsConnected)
                    return false;
                if (pos == null || double.IsNaN(pos.X) || double.IsNaN(pos.Y) || double.IsNaN(pos.Z))
                {
                    LogService.Instance.Error($"AxesAbsMove3D Eror,Target Position Stage_X:{pos?.X} Stage_Y:{pos?.Y} Stage_Z:{pos?.Z}", logModule);
                    return false;
                }
                if (!CheckAxisSoftLimit(eAxisName.Stage_X.ToString(), pos.X)) return false;
                if (!CheckAxisSoftLimit(eAxisName.Stage_Y.ToString(), pos.Y)) return false;
                if (!CheckAxisSoftLimit(eAxisName.Stage_Z.ToString(), pos.Z)) return false;
                if (!CheckTopPinCylinder()) return false;

                LogService.Instance.Info($"AxesAbsMove3D Start,Target Position Stage_X:{pos.X} Stage_Y:{pos.Y} Stage_Z:{pos.Z}", logModule);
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
                if (!GlobalData.CommonConfig.ACSEnable) return true;
                if (!IsConnected)
                    return false;

                if (pos == null || double.IsNaN(pos.X) || double.IsNaN(pos.Y) || double.IsNaN(pos.Z) || double.IsNaN(pos.Theta))
                {
                    LogService.Instance.Error($"AxesAbsMoveAll Eror,Target Position Stage_X:{pos?.X} Stage_Y:{pos?.Y} Stage_Z:{pos?.Z} Stage_R:{pos?.Theta}", logModule);
                    return false;
                }

                if (!CheckAxisSoftLimit(eAxisName.Stage_X.ToString(), pos.X)) return false;
                if (!CheckAxisSoftLimit(eAxisName.Stage_Y.ToString(), pos.Y)) return false;
                if (!CheckAxisSoftLimit(eAxisName.Stage_Z.ToString(), pos.Z)) return false;
                if (!CheckAxisSoftLimit(eAxisName.Stage_R.ToString(), pos.Theta)) return false;
                if (!CheckTopPinCylinder()) return false;

                LogService.Instance.Info($"AxesAbsMoveAll Start,Target Position Stage_X:{pos.X} Stage_Y:{pos.Y} Stage_Z:{pos.Z} Stage_R:{pos.Theta}", logModule);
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
                if (!GlobalData.CommonConfig.ACSEnable) return true;
                if (!IsConnected)
                    return false;
                if (!CheckTopPinCylinder()) return false;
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
                    Thread.Sleep(200);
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
                if (!GlobalData.CommonConfig.ACSEnable) return true;
                if (!IsConnected)
                    return false;
                if (!CheckTopPinCylinder()) return false;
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

                    //Y轴运动到飞拍的终点
                    AxisY!.MoveAbsolute(pointY.LastOrDefault() + (dir ? 1 : -1));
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
                LogService.Instance.Warn($"{axisName}轴运动越界，目标位置：{targetPosition}，软极限范围：[{negativeSoftLimit}, {positiveSoftLimit}]", logModule);
                return false;
            }
            return true;
        }
        private bool CheckTopPinCylinder()
        {
            //if (!IoControl!.SetPinCylinderUp(false))
            //{
            //    LogService.Instance.Warn($"未检测到顶PIN气缸在缩回状态，禁止移动", logModule);
            //    return false;
            //}
            //if (!IoControl!.GetTopPinCylDownArrive())
            //{
            //    LogService.Instance.Warn($"未检测到顶PIN气缸在缩回状态，禁止移动", logModule);
            //    return false;
            //}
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
    }
}
