using ACS.SPiiPlusNET;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Printing;
using System.Reflection;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Motion
{
    public class MotionAxis
    {

        public string ModuleName { get; set; } = "Axis";
        public Api? Channel { get; set; }

        public MotionParam? MotionInfo { get; set; }

        public bool IsConnected { get; set; }

        private int AxisNumber { get; set; }

        public Axis Axis { get; set; }

        public string AxisName { get; set; }

        private int HomeBufferIndex { get; set; }

        /// <summary>
        /// 到达最大速度加速度段所用时间
        /// </summary>
        private double accTime = 0;
        /// <summary>
        /// 到达最大速度运动的距离
        /// </summary>
        private double minPos = 0;
        /// <summary>
        /// 单轴运动安全事件
        /// </summary>
        private event Func<double, bool>? SingleAxisMotionSafetyEvent;
        /// <summary>
        /// 单轴回零安全事件
        /// </summary>
        private event Func<bool>? SingleAxisHomeSafetyEvent;
        public MotionAxis(int axisNumber, int homeBufferIndex, string axisName)
        {
            AxisNumber = axisNumber;
            Axis = (Axis)axisNumber;
            HomeBufferIndex = homeBufferIndex;
            AxisName = axisName;

            var motionSafetyController = NavService.Services?.GetService<MotionSafetyController>();
            SingleAxisMotionSafetyEvent = motionSafetyController!.CheckSingleAxisMotionSafety(AxisName);
            SingleAxisHomeSafetyEvent = motionSafetyController!.CheckSingleAxisHomeSafety(AxisName);
        }
        public bool Home(int timeout = 120000)
        {

            try
            {
                if (!(bool)SingleAxisHomeSafetyEvent!.Invoke())
                    return false;

                LogService.Instance.Info($"Axis {AxisName} Home Start", ModuleName);
                // 检查缓冲区是否存在
                double existingBufferCount = Channel!.GetBuffersCount();
                ProgramBuffer buffer = (ProgramBuffer)HomeBufferIndex;
                // 停止缓冲区
                Channel.StopBuffer(buffer);
                // 运行回原点程序
                Channel.RunBuffer(buffer, null);
                // 等待程序编译完成
                int retryCount = 0;
                ProgramStates state;

                do
                {
                    state = Channel.GetProgramState(buffer);
                    Thread.Sleep(200);
                    retryCount++;
                } while (state != ProgramStates.ACSC_PST_COMPILED && retryCount < timeout / 200);

                if (state != ProgramStates.ACSC_PST_COMPILED)
                {
                    LogService.Instance.Info($"Axis {AxisName} Home Timeout", ModuleName);
                    return false;
                }
                // 等待回原点完成
                Channel.WaitProgramEnd(buffer, timeout);

                // 停止缓冲区
                Channel.StopBuffer(buffer);
                LogService.Instance.Info($"Axis {AxisName} Home End", ModuleName);
                Thread.Sleep(1000);
                SetParam(MotionInfo!);

                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Info($"Axis {AxisName} Home Fail" + ex.Message, ModuleName);
                return false;
            }
        }

        /// <summary>
        /// 绝对运动
        /// </summary>
        /// <param name="pos"></param>
        /// <returns></returns>
        public bool MoveAbsolute(double pos)
        {
            if (!IsConnected) return false;
            try
            {
                if (!(bool)SingleAxisMotionSafetyEvent!.Invoke(pos))
                    return false;

                LogService.Instance.Info($"Axis {AxisName} MoveAbsolute Start", ModuleName);
                if (!CheckServoEnable() || !EnableServo(true))
                    return false;
                // 执行绝对运动
                DateTime startTime = DateTime.Now;
                Channel!.ToPoint(MotionFlags.ACSC_NONE, Axis, pos);

                double distance = Math.Abs(pos - GetPosition());
                if (!WaitMotion(GetRuningTime(distance)))
                    return false;

                Channel.EndSequence(Axis);
              
                LogService.Instance.Info($"Axis {AxisName} MoveAbsolute End,Motion Time {(DateTime.Now - startTime).TotalMilliseconds}ms", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                Stop();
                LogService.Instance.Warn($"绝对运动失败: {ex.Message}", ModuleName);
                return false;
            }

        }
        /// <summary>
        /// 相对运动
        /// </summary>
        /// <param name="pos"></param>
        /// <returns></returns>
        public bool MoveRelative(double pos)
        {
            if (!IsConnected) return false;
            try
            {
                double targetPosition = GetPosition() + pos;
                if (!(bool)SingleAxisMotionSafetyEvent!.Invoke(targetPosition))
                    return false;
                LogService.Instance.Info($"Axis {AxisName} MoveRelative Start", ModuleName);

                if (!CheckServoEnable() || !EnableServo(true))
                    return false;

                DateTime startTime = DateTime.Now;
                Channel!.ToPoint(MotionFlags.ACSC_AMF_RELATIVE, Axis, pos);

                if (!WaitMotion(GetRuningTime(pos)))
                    return false;
                
                LogService.Instance.Info($"Axis {AxisName} MoveRelative End,Motion Time {(DateTime.Now - startTime).TotalMilliseconds}ms", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                Stop();
                LogService.Instance.Warn($"相对运动失败: {ex.Message}", ModuleName);
                return false;
            }
        }

        public bool MoveJog(bool dir)
        {
            if (!IsConnected) return false;
            try
            {
                LogService.Instance.Info($"Axis {AxisName} MoveJog Start", ModuleName);
                if (!CheckServoEnable() || !EnableServo(true))
                    return false;
                double speed = dir ? /*MotionInfo!.Velocity*/10 : -10/*MotionInfo!.Velocity*/;
                Channel!.Jog(MotionFlags.ACSC_AMF_VELOCITY, Axis, speed);
                return true;
            }
            catch (Exception ex)
            {
                Stop();
                LogService.Instance.Warn($"JOG运动失败: {ex.Message}", ModuleName);
                return false;
            }
        }

        public bool WaitMotion(int timeout = 120000)
        {
            try
            {
                LogService.Instance.Info($"Axis {AxisName} WaitMotion Start Timeout:{timeout}", ModuleName);

                Channel!.WaitMotionEnd((Axis)AxisNumber, timeout);
                LogService.Instance.Info($"Axis {AxisName} WaitMotion End", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                Stop();
                LogService.Instance.Warn($"等待运动完成失败: {ex.Message}", ModuleName);
                return false;
            }
        }

        public bool SetParam(MotionParam param)
        {
            try
            {
                LogService.Instance.Info($"Axis {AxisName} SetParam Start");
                this.MotionInfo = param;
                Channel!.SetJerk(Axis, param.Jerk);
                Channel.SetAcceleration(Axis, param.Acceleration);
                Channel.SetDeceleration(Axis, param.Deceleration);
                Channel.SetKillDeceleration(Axis, param.KillDeceleration);
                Channel.SetVelocity(Axis, param.Velocity);

                LogService.Instance.Info($"Axis {AxisName} SetParam End", ModuleName);

                accTime = Math.Pow(MotionInfo.Velocity / MotionInfo.Jerk, 1.0 / 2.0);
                minPos = 2 * MotionInfo.Jerk * Math.Pow(accTime, 3);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"等待运动完成失败: {ex.Message}", ModuleName);
                return false;
            }

        }

        public double GetPosition()
        {
            if (!IsConnected) return 0;
            try
            {
                double pos = 0;
                if (AxisName == eAxisName.Y.ToString())
                {
                    double pos1 = Channel!.GetFPosition((Axis)0);
                    double pos2 = Channel!.GetFPosition((Axis)2);
                    pos = pos1;

                }
                else if (AxisName == eAxisName.Y2.ToString())
                {
                    double pos1 = Channel!.GetFPosition((Axis)0);
                    double pos2 = Channel!.GetFPosition((Axis)2);
                    pos = pos2 /*+ pos1;*/;
                }
                else { pos = Channel!.GetFPosition(Axis); }

                return pos;
            }
            catch
            {
                return 0;
            }
        }


        public long GetAxisState()
        {
            try
            {
                if (!IsConnected) return 0;

                long ret = 0;

                MotorStates state = Channel!.GetMotorState(Axis);
                AxisStates axisState = Channel.GetAxisState(Axis);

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
                SafetyControlMasks safety = Channel.GetSafetyInputPort(Axis);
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

                LogService.Instance.Warn($"刷新轴的状态失败:{ex.Message}", ModuleName);
                throw;
            }
        }


        public bool EnableServo(bool enable, int timeout = 3000)
        {
            if (!IsConnected) return false;
            try
            {
                LogService.Instance.Info($"Axis {AxisName} EnableServo Start", ModuleName);
                MotorStates state = Channel!.GetMotorState(Axis);
                bool isEnabled = (state & MotorStates.ACSC_MST_ENABLE) > 0;

                if (enable && !isEnabled)
                {
                    Channel.Enable(Axis);
                    Channel.WaitMotorEnabled(Axis, 1, timeout);
                }
                else if (isEnabled && !enable)
                {
                    Channel.Disable(Axis);
                }
                LogService.Instance.Info($"Axis {AxisName} EnableServo End", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"设置伺服使能失败:{ex.Message}", ModuleName);
                return false;
            }
        }

        public bool CheckServoEnable()
        {
            if (!IsConnected) return false;
            try
            {
                MotorStates state = Channel!.GetMotorState(Axis);
                return (state & MotorStates.ACSC_MST_ENABLE) > 0;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"获取伺服使能失败:{ex.Message}", ModuleName);
                return false;
            }
        }

        public void Stop()
        {
            if (!IsConnected) return;

            try
            {
                LogService.Instance.Info($"Axis {AxisName} Stop Start", ModuleName);
                Channel!.Halt(Axis);
                // 停止回原点缓冲区
                Channel.StopBuffer((ProgramBuffer)HomeBufferIndex);
                LogService.Instance.Info($"Axis {AxisName} Stop End", ModuleName);
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"停止轴失败: {ex.Message}", ModuleName);
            }
        }

        private int GetRuningTime(double distance)
        {
            int runTime = 60000;
            double slope = 1 + 0.09;
            distance = Math.Abs(distance);
            try
            {
                if (distance <= minPos)
                {
                    runTime = Convert.ToInt32(4 * Math.Pow(distance / (2 * MotionInfo!.Jerk), 1.0 / 3.0) * 1000 * slope) + 10000;
                }
                else
                {
                    runTime = Convert.ToInt32((4 * accTime + (distance - minPos) / MotionInfo!.Velocity) * 1000 * slope) + 10000;
                }

                return runTime;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"获取当前速度轴运行时间失败: {ex.Message}", ModuleName);
                return 60000;
            }

        }
        /// <summary>
        /// 清除错误
        /// </summary>
        public bool FaultClear()
        {
            if (!IsConnected) return false;

            try
            {
                LogService.Instance.Info($"Axis {AxisName} ClearError Start", ModuleName);
                Channel!.FaultClear(Axis);
                LogService.Instance.Info($"Axis {AxisName} ClearError End", ModuleName);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"清楚错误失败,轴{AxisName}: {ex.Message}", ModuleName);
                return false;
            }
        }

        private int GetRuningTime(double distance)
        {
            int runTime = 60000;
            double slope = 1 + 0.09;
            distance = Math.Abs(distance);
            try
            {
                //if (distance <= minPos)
                //{
                //    runTime = Convert.ToInt32(4 * Math.Pow(distance / (2 * MotionInfo!.Jerk), 1.0 / 3.0) * 1000 * slope) + 10000;
                //}
                //else
                //{
                //    runTime = Convert.ToInt32((4 * accTime + (distance - minPos) / MotionInfo!.Velocity) * 1000 * slope) + 10000;
                //}
                
                runTime = Convert.ToInt32((4 * (MotionInfo!.Velocity / MotionInfo.Acceleration) + distance / MotionInfo.Velocity) * 1000) + 10000;

                return runTime;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"获取当前速度轴运行时间失败: {ex.Message}", ModuleName);
                return 60000;
            }

        }


        public double GetVelocity()
        {
            try
            {
                double velocity = Channel!.GetVelocity(Axis);
                return velocity;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"读取轴速度失败: {ex.Message}", ModuleName);
                return 10;
            }

        }
        public double GetAcc()
        {
            try
            {
                double acc = Channel!.GetAcceleration(Axis);
                return acc;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"读取轴速度失败: {ex.Message}", ModuleName);
                return 10;
            }

        }
    }
}
