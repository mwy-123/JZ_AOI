using ACS.SPiiPlusNET;
using JZNB.AOI.MotionIo.Communication;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.MotionIo.Motion.ACS
{

    /// <summary>
    /// ACS轴控制服务实现
    /// </summary>
    public class ACSMotion : IMotion
    {
        #region 接口实现属性
        /// <summary>
        /// 轴号
        /// </summary>
        public int AxisNum { get; private set; }

        /// <summary>
        /// 轴名称
        /// </summary>
        public string AxisName { get; private set; }

        /// <summary>
        /// 卡名称
        /// </summary>
        public string CardName { get; private set; }

        /// <summary>
        /// 回原点缓冲区索引
        /// </summary>
        public int HomeBufferIndex { get; private set; }

        /// <summary>
        /// 是否连接
        /// </summary>
        public bool IsConnected => ACSCommunicationCore.Instance?.IsConnected ?? false;
        #endregion

        #region ACS轴特有的属性
        /// <summary>
        /// 加速度
        /// </summary>
        public double AccelerationSpeed { get; set; }

        /// <summary>
        /// 减速度
        /// </summary>
        public double DecelerationSpeed { get; set; }

        /// <summary>
        /// 加加速度
        /// </summary>
        public double JerkSpeed { get; set; }

        /// <summary>
        /// 减减速度
        /// </summary>
        public double KillDecelerationSpeed { get; set; }

        /// <summary>
        /// 轴是否在负限位
        /// </summary>
        public bool IsAxisNL { get; private set; }

        /// <summary>
        /// 轴是否在正限位
        /// </summary>
        public bool IsAxisPL { get; private set; }

        /// <summary>
        /// 轴是否使能
        /// </summary>
        public bool IsServoEnable { get; private set; }

        /// <summary>
        /// 伺服到位标志位，1为到位
        /// </summary>
        public bool IsInPos { get; private set; }

        /// <summary>
        /// 规划器标志位，1为正在执行
        /// </summary>
        public bool IsProRun { get; private set; }

        /// <summary>
        /// 伺服报错标志位，1为报警
        /// </summary>
        public bool ServoAlarm { get; private set; }
        #endregion

        #region 私有字段
        private const int DefaultTimeout = 10000;
        private double _targetPos = 0;

        protected Api Channel => ACSCommunicationCore.Instance.Channel;
        #endregion

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="axisNo">轴号</param>
        /// <param name="axisName">轴名称</param>
        /// <param name="homeBufferIndex">回原点缓冲区索引</param>
        /// <param name="cardName">卡名称</param>
        public ACSMotion(int axisNo, string axisName, int homeBufferIndex, string cardName = "ACS")
        {
            AxisNum = axisNo;
            AxisName = axisName ?? $"Axis_{axisNo}";
            HomeBufferIndex = homeBufferIndex;
            CardName = cardName;

            // 初始化默认参数
            //SetDefaultSpeedParameters();
        }

        /// <summary>
        /// 设置编码器的数值
        /// </summary>
        public void SetAxisEncPos(double pos)
        {
            if (!IsConnected || AxisNum < 0) return;

            Axis axis = (Axis)AxisNum;
            try
            {
                Channel.SetFPosition(axis, pos);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置编码器位置失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 设置轴的命令数值
        /// </summary>
        public void SetAxisComPos(double pos)
        {
            if (!IsConnected || AxisNum < 0) return;

            Axis axis = (Axis)AxisNum;
            try
            {
                Channel.SetRPosition(axis, pos);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置命令位置失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 获取编码器数值
        /// </summary>
        public double GetAxisEncPos()
        {
            if (!IsConnected || AxisNum < 0) return 0;

            Axis axis = (Axis)AxisNum;
            try
            {
                return Channel.GetFPosition(axis);
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// 获取命令数值
        /// </summary>
        public double GetAxisComPos()
        {
            if (!IsConnected || AxisNum < 0) return 0;

            Axis axis = (Axis)AxisNum;
            try
            {
                return Channel.GetRPosition(axis);
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// 获取轴的状态
        /// </summary>
        public bool RefreshAxisStatus()
        {
            try
            {
                if (!IsConnected || AxisNum < 0) return false;

                Axis axis = (Axis)AxisNum;
                long ret = 0;

                MotorStates state = Channel.GetMotorState(axis);
                AxisStates axisState = Channel.GetAxisState(axis);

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
                SafetyControlMasks safety = Channel.GetSafetyInputPort(axis);
                if ((safety & SafetyControlMasks.ACSC_SAFETY_LL) > 0)
                    ret += 0x0010; // 负限位
                if ((safety & SafetyControlMasks.ACSC_SAFETY_RL) > 0)
                    ret += 0x0020; // 正限位
                if ((safety & SafetyControlMasks.ACSC_SAFETY_DRIVE) > 0)
                    ret += 0x0040; // 驱动报警

                // 更新状态属性
                IsProRun = (0x0001 & ret) > 0;
                IsServoEnable = (0x0002 & ret) > 0;
                IsInPos = (0x0008 & ret) > 0;
                IsAxisNL = (0x0010 & ret) > 0;
                IsAxisPL = (0x0020 & ret) > 0;
                ServoAlarm = (0x0040 & ret) > 0;

                return true;
            }
            catch (Exception ex)
            {
                // 记录日志
                // LogService.Instance.Warn($"刷新轴的状态失败:{ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 设置轴的使能
        /// </summary>
        public int SetServoEnable(bool IsEnable = true)
        {
            if (!IsConnected) return -1;

            try
            {
                if (AxisNum < 0 && !IsEnable)
                {
                    Channel.DisableAll();
                    return 0;
                }
                else if (AxisNum < 0 && IsEnable)
                {
                    // 使能所有轴
                    for (int i = 0; i < Math.Abs(AxisNum); i++)
                    {
                        Channel.Enable((Axis)i);
                        Channel.WaitMotorEnabled((Axis)i, 1, DefaultTimeout);
                    }
                    return 0;
                }

                Axis axis = (Axis)AxisNum;
                MotorStates state = Channel.GetMotorState(axis);
                bool isEnabled = (state & MotorStates.ACSC_MST_ENABLE) > 0;

                if (IsEnable && !isEnabled)
                {
                    Channel.Enable(axis);
                    Channel.WaitMotorEnabled(axis, 1, DefaultTimeout);
                }
                else if (isEnabled && !IsEnable)
                {
                    Channel.Disable(axis);
                }

                return 0;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置伺服使能失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 判读指定轴是否已使能
        /// </summary>
        public bool CheckServoEnable()
        {
            if (!IsConnected) return false;

            try
            {
                Axis axis = (Axis)AxisNum;
                MotorStates state = Channel.GetMotorState(axis);
                return (state & MotorStates.ACSC_MST_ENABLE) > 0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 相对运动
        /// </summary>
        public int AxisRelMoveWithVel(double increPos, double MoveVel)
        {
            if (!IsConnected || AxisNum < 0) return -1;

            try
            {
                Axis axis = (Axis)AxisNum;
                Channel.ExtToPoint(MotionFlags.ACSC_AMF_RELATIVE, axis, increPos, MoveVel, MoveVel / 3);
                return 0;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"相对运动失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 单轴绝对运动
        /// </summary>
        public int AxisAbsMoveWithVel(double tarPos, double MoveVel)
        {
            if (!IsConnected || AxisNum < 0) return -1;

            try
            {
                _targetPos = tarPos;
                tarPos = Math.Round(tarPos, 4);

                Axis axis = (Axis)AxisNum;

                // 先使能
                SetServoEnable(true);

                // 保存当前速度
                double currentVel = Channel.GetVelocity(axis);

                // 设置新速度
                Channel.SetVelocity(axis, MoveVel);

                // 执行绝对运动
                Channel.ExtToPoint(MotionFlags.ACSC_NONE, axis, tarPos, MoveVel, MoveVel / 3);

                // 恢复原速度（可选）
                // Channel.SetVelocity(axis, currentVel);

                return 0;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"绝对运动失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// JOG运动
        /// </summary>
        public void JogMove(double vel)
        {
            if (!IsConnected) return;

            try
            {
                SetServoEnable(true);
                Channel.Jog(MotionFlags.ACSC_AMF_VELOCITY, (Axis)AxisNum, vel);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"JOG运动失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 轴停止
        /// </summary>
        public void StopAxis()
        {
            if (!IsConnected || AxisNum < 0) return;

            try
            {
                Axis axis = (Axis)AxisNum;
                Channel.Halt(axis);

                // 停止回原点缓冲区
                Channel.StopBuffer((ProgramBuffer)HomeBufferIndex);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"停止轴失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 设置高速比较并移动到目标位置
        /// </summary>
        public void SetPosComOutAndMovWiVel(double plTime, double startPos, double endPos, double interval, double Vel, int outpuIndex = 0)
        {
            if (!IsConnected) return;

            try
            {
                Axis axis = (Axis)AxisNum;
                int outputBitCode = 0x000;

                // 保存当前速度
                // double currentVel = Channel.GetVelocity(axis);

                // 设置新速度
                Channel.SetVelocity(axis, Vel);

                // 配置PEG输出
                Channel.AssignPegNT(axis, 0, outputBitCode);
                Channel.AssignPegOutputsNT(axis, outpuIndex, outputBitCode);

                // 设置PEG比较
                Channel.PegIncNT(MotionFlags.ACSC_NONE, axis, plTime, startPos, interval, endPos,
                    Api.ACSC_NONE, Api.ACSC_NONE);

                // 等待PEG就绪
                Channel.WaitPegReadyNT(axis, DefaultTimeout);

                // 启动PEG
                Channel.StartPegNT(axis);

                // 执行运动
                Channel.ExtToPoint(MotionFlags.ACSC_NONE, axis, endPos, Vel, Vel / 2);

                // 恢复原速度（可选）
                // Channel.SetVelocity(axis, currentVel);

                // 停止PEG
                Channel.StopPegNT(axis);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置高速比较运动失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 设置轴的运动速度
        /// </summary>
        public void SetVelocity(double velocity)
        {
            try
            {
                Axis axis = (Axis)AxisNum;
                Channel.SetVelocity(axis, velocity);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置速度失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 设置加速度
        /// </summary>
        public void SetAcceleration(double v)
        {
            try
            {
                Axis axis = (Axis)AxisNum;
                Channel.SetAcceleration(axis, v);
                AccelerationSpeed = v;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置加速度失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 设置减速度
        /// </summary>
        public void SetDeceleration(double v)
        {
            try
            {
                Axis axis = (Axis)AxisNum;
                Channel.SetDeceleration(axis, v);
                DecelerationSpeed = v;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置减速度失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 设置紧急停止减速度
        /// </summary>
        public void SetKillDeceleration(double v)
        {
            try
            {
                Axis axis = (Axis)AxisNum;
                Channel.SetKillDeceleration(axis, v);
                KillDecelerationSpeed = v;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置紧急停止减速度失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 设置曲线运动的速度
        /// </summary>
        public void SetJerk(double v)
        {
            try
            {
                Axis axis = (Axis)AxisNum;
                Channel.SetJerk(axis, v);
                JerkSpeed = v;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"设置Jerk失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 获取速度
        /// </summary>
        public double GetVelocity()
        {
            try
            {
                Axis axis = (Axis)AxisNum;
                return Channel.GetVelocity(axis);
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// 获取加速度
        /// </summary>
        public double GetAcceleration()
        {
            try
            {
                Axis axis = (Axis)AxisNum;
                return Channel.GetAcceleration(axis);
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// 获取减速度
        /// </summary>
        public double GetDeceleration()
        {
            try
            {
                Axis axis = (Axis)AxisNum;
                return Channel.GetDeceleration(axis);
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// 获取紧急停止的减速度
        /// </summary>
        public double GetKillDeceleration()
        {
            try
            {
                Axis axis = (Axis)AxisNum;
                return Channel.GetKillDeceleration(axis);
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// 获取曲线运动的速度
        /// </summary>
        public double GetJerk()
        {
            try
            {
                Axis axis = (Axis)AxisNum;
                return Channel.GetJerk(axis);
            }
            catch
            {
                return 0;
            }
        }

        /// <summary>
        /// 指定轴使用指定的Buffer回原点，同时等待回原点完成
        /// </summary>
        public bool AxisHome()
        {
            if (!IsConnected) return false;

            try
            {
                // 先使能
                SetServoEnable(true);

                // 检查缓冲区是否存在
                double existingBufferCount = Channel.GetBuffersCount();
                if (HomeBufferIndex > existingBufferCount)
                {
                    throw new InvalidOperationException($"回原点缓冲区索引{HomeBufferIndex}超出范围");
                }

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
                    System.Threading.Thread.Sleep(200);
                    retryCount++;
                } while (state != ProgramStates.ACSC_PST_COMPILED && retryCount < 50);

                if (state != ProgramStates.ACSC_PST_COMPILED)
                {
                    return false;
                }

                // 等待回原点完成
                Channel.WaitProgramEnd(buffer, 3 * DefaultTimeout);

                // 停止缓冲区
                Channel.StopBuffer(buffer);

                // 恢复默认速度参数（可选）
                // SetDefaultSpeedParameters();

                return true;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"回原点失败: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 等待轴运动完成
        /// </summary>
        public void WaitMotion(int timeout = DefaultTimeout)
        {
            try
            {
                Axis axis = (Axis)AxisNum;
                Channel.WaitMotionEnd(axis, timeout);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"等待运动完成失败: {ex.Message}", ex);
            }
        }

        #region 辅助方法
        /// <summary>
        /// 设置默认速度参数
        /// </summary>
        private void SetDefaultSpeedParameters()
        {
            SetVelocity(100);
            SetAcceleration(1000);
            SetDeceleration(1000);
            SetJerk(10000);
            SetKillDeceleration(5000);
        }

        /// <summary>
        /// 判断轴是否在运动中
        /// </summary>
        /// <returns>运动状态</returns>
        public bool? IsInMove()
        {
            try
            {
                RefreshAxisStatus();
                return IsProRun;
            }
            catch
            {
                return null;
            }
        }
        #endregion
    }
}
