using ACS.SPiiPlusNET;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using System;
using System.Collections.Generic;
using System.Linq;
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
        public MotionAxis(int axisNumber, int homeBufferIndex, string axisName)
        {
            AxisNumber = axisNumber;
            Axis = (Axis)axisNumber;
            HomeBufferIndex = homeBufferIndex;
            AxisName = axisName;
        }
        public bool Home(int timeout = 10000)
        {
            try
            {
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
                LogService.Instance.Warn($"回原点运动失败:{ex.Message}", ModuleName);
                return false;
            }
        }


        public bool MoveAbsolute(double pos)
        {
            if (!IsConnected) return false;
            try
            {
                if (!CheckServoEnable())
                {
                    EnableServo(true);
                }
                // 执行绝对运动
                //Channel!.ExtToPoint(MotionFlags.ACSC_NONE, Axis, pos, MotionInfo!.Velocity, 0);
                Channel!.ToPoint(MotionFlags.ACSC_NONE, Axis, pos);
                WaitMotion();
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"绝对运动失败: {ex.Message}", ModuleName);
                return false;
            }

        }
        public bool MoveRelative(double pos)
        {
            if (!IsConnected) return false;
            try
            {
                Channel!.ToPoint(MotionFlags.ACSC_AMF_RELATIVE, Axis, pos);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"相对运动失败: {ex.Message}", ModuleName);
                return false;
            }
        }

        public bool MoveJog(bool dir)
        {
            if (!IsConnected) return false;
            try
            {
                double speed = dir ? /*MotionInfo!.Velocity*/10 : -10/*MotionInfo!.Velocity*/;
                Channel!.Jog(MotionFlags.ACSC_AMF_VELOCITY, Axis, speed);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"JOG运动失败: {ex.Message}", ModuleName);
                return false;
            }
        }

        public bool WaitMotion(int timeout = 3000)
        {
            try
            {
                Channel!.WaitMotionEnd((Axis)AxisNumber, 10000);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"等待运动完成失败: {ex.Message}", ModuleName);
                return false;
            }
        }

        public bool SetParam(MotionParam param)
        {
            try
            {
                this.MotionInfo = param;
                Channel!.SetJerk(Axis, param.Jerk);
                Channel.SetAcceleration(Axis, param.Acceleration);
                Channel.SetDeceleration(Axis, param.Deceleration);
                Channel.SetKillDeceleration(Axis, param.KillDeceleration);
                Channel.SetVelocity(Axis, param.Velocity);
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
                return Channel!.GetFPosition(Axis);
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
                return 0;
            }
        }


        public bool EnableServo(bool enable, int timeout = 3000)
        {
            if (!IsConnected) return false;
            try
            {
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

                Channel!.Halt(Axis);
                // 停止回原点缓冲区
                Channel.StopBuffer((ProgramBuffer)HomeBufferIndex);
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"停止轴失败: {ex.Message}", ModuleName);
            }
        }
        private double GetVelocity()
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
    }
}
