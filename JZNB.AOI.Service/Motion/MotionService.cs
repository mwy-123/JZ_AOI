using ACS.SPiiPlusNET;
using JZNB.AOI.Common;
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

namespace JZNB.AOI.Service.Motion
{
    public class MotionService : IMotionService
    {
        private Api Channel { get; set; }  = new Api();
        private bool IsPoiToPoi = true;
        private string logModule = "Motion";

        private MotionInfo motionInfo=new MotionInfo();
        /// <summary>
        /// 回原点缓冲区索引
        /// </summary>
        public int HomeBufferIndex { get; private set; }


        public bool IsConnected => Channel.IsConnected;

        public void AxisGoTo(PointInfo point)
        {
            if (point != null)
            {
                Channel.ExtToPoint(MotionFlags.ACSC_NONE, (Axis)2, 0, motionInfo.Speed, motionInfo.Speed / 3);
                WaitMotion(2);
                Channel.ExtToPoint(MotionFlags.ACSC_NONE, (Axis)0, point.x, motionInfo.Speed, motionInfo.Speed / 3);
                Channel.ExtToPoint(MotionFlags.ACSC_NONE, (Axis)1, point.y, motionInfo.Speed, motionInfo.Speed / 3);
                Channel.ExtToPoint(MotionFlags.ACSC_NONE, (Axis)3, point.t, motionInfo.Speed, motionInfo.Speed / 3);
                WaitMotion(1);
                WaitMotion(2);
                WaitMotion(3);
                Channel.ExtToPoint(MotionFlags.ACSC_NONE, (Axis)2, point.z, motionInfo.Speed, motionInfo.Speed / 3);
                WaitMotion(2);
            }
        }

        public void AxisJumpTo(PointInfo point, double nLimitZ)
        {
            if (point != null)
            {
                Channel.ExtToPoint(MotionFlags.ACSC_NONE, (Axis)2, point.z, motionInfo.Speed, motionInfo.Speed / 3);
                Channel.ExtToPoint(MotionFlags.ACSC_NONE, (Axis)0, point.x, motionInfo.Speed, motionInfo.Speed / 3);
                Channel.ExtToPoint(MotionFlags.ACSC_NONE, (Axis)1, point.y, motionInfo.Speed, motionInfo.Speed / 3);
                Channel.ExtToPoint(MotionFlags.ACSC_NONE, (Axis)3, point.t, motionInfo.Speed, motionInfo.Speed / 3);
                WaitMotion(0);
                WaitMotion(1);
                WaitMotion(3);
                WaitMotion(2);
            }
        }

        public bool CheckServoEnable(int axis)
        {
            if (!IsConnected) return false;
            try
            {
                Axis aAxis = (Axis)axis;
                MotorStates state = Channel.GetMotorState(aAxis);
                return (state & MotorStates.ACSC_MST_ENABLE) > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"获取伺服使能失败:{ex.Message}", logModule);
                return false;
            }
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

        public bool Enable(int axis, bool enable, int timeout = 3000)
        {
            if (!IsConnected) return false;
            try
            {
                Axis aAxis = (Axis)axis;
                MotorStates state = Channel.GetMotorState(aAxis);
                bool isEnabled = (state & MotorStates.ACSC_MST_ENABLE) > 0;

                if (enable && !isEnabled)
                {
                    Channel.Enable(aAxis);
                    Channel.WaitMotorEnabled(aAxis, 1, timeout);
                }
                else if (isEnabled && !enable)
                {
                    Channel.Disable(aAxis);
                }

                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"设置伺服使能失败:{ex.Message}", logModule);
                return false;
            }
        }

        public long GetAxisState(int axis)
        {
            try
            {
                if (!IsConnected || axis < 0) return 0;

                Axis aAxis = (Axis)axis;
                long ret = 0;

                MotorStates state = Channel.GetMotorState(aAxis);
                AxisStates axisState = Channel.GetAxisState(aAxis);

                // 解析运动状态
                if (Convert.ToBoolean(state & MotorStates.ACSC_MST_MOVE))
                {
                    ret += 0x0001; // 运动状态
                }
                if (Convert.ToBoolean(state & MotorStates.ACSC_MST_ENABLE))
                {
                    ret += 0x0002; // 使能状态
                }
                if (Convert.ToBoolean(state & MotorStates.ACSC_MST_ACC))
                {
                    ret += 0x0004; // 加速状态
                }
                if (Convert.ToBoolean(state & MotorStates.ACSC_MST_INPOS))
                {
                    ret += 0x0008; // 到位状态
                }

                // 获取安全输入端口状态（限位等）
                SafetyControlMasks safety = Channel.GetSafetyInputPort(aAxis);
                if ((safety & SafetyControlMasks.ACSC_SAFETY_LL) > 0)
                    ret += 0x0010; // 负限位
                if ((safety & SafetyControlMasks.ACSC_SAFETY_RL) > 0)
                    ret += 0x0020; // 正限位
                if ((safety & SafetyControlMasks.ACSC_SAFETY_DRIVE) > 0)
                    ret += 0x0040; // 驱动报警


                return ret;
            }
            catch (Exception ex)
            {

                LogService.Instance.Warn($"刷新轴的状态失败:{ex.Message}", logModule);
                return 0;
            }
        }

        public double GetPosition(int axis)
        {
            if (!IsConnected || axis < 0) return 0;

            Axis aAxis = (Axis)axis;
            try
            {
                return Channel.GetFPosition(aAxis);
            }
            catch
            {
                return 0;
            }
        }


        public bool Home(int axis, int timeout = 10000)
        {
            if (!IsConnected) return false;

            try
            {
                // 检查缓冲区是否存在
                double existingBufferCount = Channel.GetBuffersCount();
                if (HomeBufferIndex > existingBufferCount)
                {
                    LogService.Instance.Warn($"回原点缓冲区索引{HomeBufferIndex}超出范围");
                    return false;
                }
                ProgramBuffer buffer = (ProgramBuffer)HomeBufferIndex;
                // 停止缓冲区
                Channel.StopBuffer(buffer);
                // 运行回原点程序
                Channel.RunBuffer((ProgramBuffer)axis, null);
                // 等待程序编译完成
                int retryCount = 0;
                ProgramStates state;
                do
                {
                    state = Channel.GetProgramState(buffer);
                    Thread.Sleep(200);
                    retryCount++;
                } while (state != ProgramStates.ACSC_PST_COMPILED && retryCount < 50);

                if (state != ProgramStates.ACSC_PST_COMPILED)
                {
                    return false;
                }
                // 等待回原点完成
                Channel.WaitProgramEnd(buffer, timeout);

                // 停止缓冲区
                Channel.StopBuffer(buffer);

                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"回原点运动失败:{ex.Message}", logModule);
                return false;
            }
        }

        public bool MoveAbsolute(int axis, double pos)
        {
            if (!IsConnected || axis < 0) return false;
            try
            {
                Axis aAxis = (Axis)axis;
                // 执行绝对运动
                Channel.ExtToPoint(MotionFlags.ACSC_NONE, aAxis, pos, motionInfo.Speed, motionInfo.Speed / 3);
                WaitMotion(axis);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"绝对运动失败: {ex.Message}", logModule);
                return false;
            }

        }

        public bool MoveJog(int axis, bool dir)
        {
            if (!IsConnected) return false;
            try
            {
                Axis aAxis = (Axis)axis;
                double speed = dir ? motionInfo.Speed : -motionInfo.Speed;
                Channel.Jog(MotionFlags.ACSC_AMF_VELOCITY, aAxis, speed);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"JOG运动失败: {ex.Message}", logModule);
                return false;
            }
        }

        public bool MoveRelative(int axis, double pos)
        {
            if (!IsConnected || axis < 0) return false;
            try
            {
                Axis aAxis = (Axis)axis;
                Channel.ExtToPoint(MotionFlags.ACSC_AMF_RELATIVE, aAxis, pos, motionInfo.Speed, motionInfo.Speed / 3);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"相对运动失败: {ex.Message}", logModule);
                return false;
            }
        }

        public bool ReadInputBit(int nCardID, int nBit)
        {
            if (!IsConnected) return false;
            try
            {
                string variableName = $"I{nBit}";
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
                throw ;
            }
        }

        public bool ReadOutputBit(int nCardID, int nBit)
        {
            if (!IsConnected) return false;

            try
            {
                string variableName = $"V{nBit}";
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
                return false;
            }
        }

        public bool SetAxisParam(int axis, MotionInfo info)
        {
            try
            {
                SetVelocity(axis, 1);
                SetAcceleration(axis, 1);
                SetDeceleration(axis, 1);
                SetKillDeceleration(axis, 1);
                SetJerk(axis, 1);
                this.motionInfo = info;
                return true;
            }
            catch (InvalidOperationException ex)
            {
                LogService.Instance.Warn($"{ex.Message}", logModule);
                return false;
            }

        }

        public void Stop(int axis)
        {
            if (!IsConnected || axis < 0) return;

            try
            {
                Axis aAxis = (Axis)axis;
                Channel.Halt(aAxis);
                // 停止回原点缓冲区
                Channel.StopBuffer((ProgramBuffer)HomeBufferIndex);
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"停止轴失败: {ex.Message}", logModule);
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
        /// <summary>
        /// 设置轴的运动速度
        /// </summary>
        private void SetVelocity(int axis, double velocity)
        {
            try
            {
                Channel.SetVelocity((Axis)axis, velocity);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置速度失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 设置加速度
        /// </summary>
        private void SetAcceleration(int axis, double v)
        {
            try
            {
                Channel.SetAcceleration((Axis)axis, v);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置加速度失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 设置减速度
        /// </summary>
        private void SetDeceleration(int axis, double v)
        {
            try
            {
                Channel.SetDeceleration((Axis)axis, v);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置减速度失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 设置紧急停止减速度
        /// </summary>
        private void SetKillDeceleration(int axis, double v)
        {
            try
            {
                Channel.SetKillDeceleration((Axis)axis, v);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置紧急停止减速度失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 设置曲线运动的速度
        /// </summary>
        private void SetJerk(int axis, double v)
        {
            try
            {
                Channel.SetJerk((Axis)axis, v);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置Jerk失败: {ex.Message}", ex);
            }
        }
        /// <summary>
        /// 等待轴运动完成
        /// </summary>
        private void WaitMotion(int axis, int timeout = 3000)
        {
            try
            {
                Channel.WaitMotionEnd((Axis)axis, timeout);
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"等待运动完成失败: {ex.Message}", logModule);
            }
        }
    }
}
