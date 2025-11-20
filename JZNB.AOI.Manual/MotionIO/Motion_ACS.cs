using ACS.SPiiPlusNET;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using System.Windows;

namespace JZNB.AOI.Manual.MotionIO
{
    public class Motion_ACS : AMotion
    {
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
        public bool IsAxisNL { get; set; }


        /// <summary>
        /// 轴是否在正限位
        /// </summary>
        public bool IsAxisPL { get; set; }
        /// <summary>
        /// 轴是否使能
        /// </summary>
        public bool IsServoEnable { get; set; }

        /// <summary>
        /// 伺服到位标志位，1为到位
        /// </summary>
        public bool IsInPos { get; set; }

        /// <summary>
        /// 规划器标志位，1为正在执行
        /// </summary>
        public bool IsProRun { get; set; }

        /// <summary>
        /// 伺服报错标志位，1为报警
        /// </summary>
        public bool ServoAlarm { get; set; }
        #endregion
        protected Api Channel
        {
            get { return ACSCommunicationCore.GetHandler().Channel; }
        }
        private double targetPos = 0;
        protected const int timeout = 10000;
        public Motion_ACS(int nAxisNo, string strAxisName, int nHomeBufferIndex)
            : base(nAxisNo, strAxisName, nHomeBufferIndex)
        {

        }

        public override int AxisAbsMoveWithVel(double tarPos, double MoveVel)
        {
            targetPos = tarPos;
            tarPos = Math.Round(tarPos, 4);
            if (!Channel.IsConnected) return -1;
            if (AxisNum < 0) return -1;
            SetServoEnable(true);
            Axis Axis = (Axis)AxisNum;
            //设置速度
            double temVale = Channel.GetVelocity(Axis);
            Channel.SetVelocity(Axis, MoveVel);

            Channel.ExtToPoint(MotionFlags.ACSC_NONE, Axis, tarPos, MoveVel, MoveVel / 3);
            double tempPos = Channel.GetFPosition(Axis);
            //int time = (int)Math.Abs((tarPos - tempPos) / MoveVel);
            //Channel.WaitMotionEnd(Axis, time * 1000 + timeout * 3);
            //Channel.EndSequence(Axis);

            return 0;
        }

        public override bool AxisHome()
        {
            if (!Channel.IsConnected) return false;
            SetServoEnable(true);
            double existbuffer = Channel.GetBuffersCount();
            if (HomeBufferIndex > existbuffer) return false;
            ProgramBuffer buffer = (ProgramBuffer)HomeBufferIndex;
            Channel.StopBuffer(buffer);
            Channel.RunBuffer(buffer, null);
            int count = 0;
            ProgramStates states = ProgramStates.ACSC_PST_RUN;

            while (ProgramStates.ACSC_PST_COMPILED != states && count < 100)
            {
                states = Channel.GetProgramState(buffer);
                System.Threading.Thread.Sleep(200);
                count++;
            }
            Channel.WaitProgramEnd(buffer, 3 * timeout);
            Channel.StopBuffer(buffer);

            //SetDefaultSpeed(AutoMoveVel, AccelerationSpeed, DecelerationSpeed, JerkSpeed, KillDecelerationSpeed);
            return true;
        }

        public override int AxisRelMoveWithVel(double increPos, double MoveVel)
        {
            if (!Channel.IsConnected) return -1;
            if (AxisNum < 0) return -1;
            //SetServoEnable(true);
            Axis Axis = (Axis)AxisNum;
            Channel.ExtToPoint(MotionFlags.ACSC_AMF_RELATIVE, Axis, increPos, MoveVel, MoveVel / 3);
            //int time = (int)Math.Abs(increPos / MoveVel);
            //Channel.WaitMotionEnd(Axis, time * 1000 + timeout * 2);
            //Channel.EndSequence(Axis);
            return 0;
        }

        public override bool CheckServoEnable()
        {
            if (!Channel.IsConnected) return false;
            Axis Axis = (Axis)AxisNum;
            MotorStates state = Channel.GetMotorState(Axis);
            return (state & MotorStates.ACSC_MST_ENABLE) > 0;
        }

        public override double GetAcceleration()
        {
            Axis axis = (Axis)AxisNum;
            double velocity = Channel.GetAcceleration(axis);
            return velocity;
        }

        public override double GetAxisComPos()
        {
            if (!Channel.IsConnected) return 0;
            if (AxisNum < 0) return 0;
            Axis Axis = (Axis)AxisNum;
            return Channel.GetRPosition(Axis);
        }

        public override double GetAxisEncPos()
        {
            if (!Channel.IsConnected) return 0;
            if (AxisNum < 0) return 0;
            Axis Axis = (Axis)AxisNum;
            double temp = Channel.GetFPosition(Axis);

            return temp;
        }

        public override double GetDeceleration()
        {
            Axis axis = (Axis)AxisNum;
            double velocity = Channel.GetDeceleration(axis);
            return velocity;
        }

        public override double GetJerk()
        {
            Axis axis = (Axis)AxisNum;
            double velocity = Channel.GetJerk(axis);
            return velocity;
        }

        public override double GetKillDeceleration()
        {
            Axis axis = (Axis)AxisNum;
            double velocity = Channel.GetKillDeceleration(axis);
            return velocity;
        }

        public override double GetVelocity()
        {
            Axis axis = (Axis)AxisNum;
            double velocity = Channel.GetVelocity(axis);
            return velocity;
        }

        public override bool? IsInMove()
        {
            throw new NotImplementedException();
        }

        public override void JogMove(double vel)
        {
            if (!Channel.IsConnected) return;
            SetServoEnable(true);
            Channel.Jog(MotionFlags.ACSC_AMF_VELOCITY, (Axis)AxisNum, vel);
        }

        public override bool RefreshAxisStatus()
        {
            try
            {
                if (!Channel.IsConnected || AxisNum < 0) return false;
                Axis Axis = (Axis)AxisNum;
                long ret = 0;
                MotorStates state = Channel.GetMotorState(Axis);
                AxisStates axisstate = Channel.GetAxisState(Axis);
                if (Convert.ToBoolean(state & MotorStates.ACSC_MST_MOVE))
                {
                    ret += 0x0001;
                }
                if (Convert.ToBoolean(state & MotorStates.ACSC_MST_ENABLE))
                {
                    ret += 0x0002;
                }
                if (Convert.ToBoolean(state & MotorStates.ACSC_MST_ACC))
                {
                    ret += 0x0004;
                }
                if (Convert.ToBoolean(state & MotorStates.ACSC_MST_INPOS))//stop
                {
                    ret += 0x0008;
                }
                SafetyControlMasks safety = Channel.GetSafetyInputPort(Axis);
                //获取限位状态
                if ((safety & SafetyControlMasks.ACSC_SAFETY_LL) > 0)
                    ret += 0x0010;
                if ((safety & SafetyControlMasks.ACSC_SAFETY_RL) > 0)
                    ret += 0x0020;
                if ((safety & SafetyControlMasks.ACSC_SAFETY_DRIVE) > 0)
                    ret += 0x0040;

                //转换轴的状态，将状态数值设置到状态对象中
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
                MessageBox.Show($"刷新轴的状态失败:{ex.Message}");
                return false;
            }
        }

        public override void SetAcceleration(double v)
        {
            Axis axis = (Axis)AxisNum;
            Channel.SetAcceleration(axis, v);
        }

        public override void SetAxisComPos(double pos)
        {
            if (!Channel.IsConnected) return;
            if (AxisNum < 0) return;
            Axis Axis = (Axis)AxisNum;
            Channel.SetRPosition(Axis, pos);
        }

        public override void SetAxisEncPos(double pos)
        {
            if (!Channel.IsConnected) return;
            if (AxisNum < 0) return;
            Axis Axis = (Axis)AxisNum;
            Channel.SetFPosition(Axis, pos);
        }

        public override void SetDeceleration(double v)
        {
            Axis axis = (Axis)AxisNum;
            Channel.SetDeceleration(axis, v);
        }

        public override void SetJerk(double v)
        {
            Axis axis = (Axis)AxisNum;
            Channel.SetJerk(axis, v);
        }

        public override void SetKillDeceleration(double v)
        {
            Axis axis = (Axis)AxisNum;
            Channel.SetKillDeceleration(axis, v);
        }

        public override void SetPosComOutAndMovWiVel(double plTime, double startPos, double endPos, double interval, double Vel, int outpuIndex = 0)
        {

            Axis axis = (Axis)AxisNum;
            int outputBitCode = 0x000;
            //double temVel = Ch.GetVelocity(axis);
            Channel.SetVelocity(axis, Vel);
            Channel.AssignPegNT(axis, 0, outputBitCode);
            Channel.AssignPegOutputsNT(axis, outpuIndex, outputBitCode);
            Channel.PegIncNT(MotionFlags.ACSC_NONE, axis, plTime, startPos, interval, endPos, Api.ACSC_NONE, Api.ACSC_NONE);
            Channel.WaitPegReadyNT(axis, timeout);
            Channel.StartPegNT(axis);
            Channel.ExtToPoint(MotionFlags.ACSC_NONE, axis, endPos, Vel, Vel / 2);
            //Ch.SetVelocity(axis, temVel);
            Channel.StopPegNT(axis);
        }

        public override int SetServoEnable(bool IsEnable)
        {
            if (!Channel.IsConnected) return -1;
            if (AxisNum < 0 && !IsEnable)
            {
                Channel.DisableAll();
                return 0;
            }
            else if (AxisNum < 0 && IsEnable)
            {
                for (int i = 0; i < AxisNum; i++)
                {
                    Channel.Enable((Axis)i);
                    Channel.WaitMotorEnabled((Axis)i, 1, timeout);
                }
                return 0;
            }
            Axis Axis = (Axis)AxisNum;
            MotorStates state = Channel.GetMotorState(Axis);
            bool bEnable = (state & MotorStates.ACSC_MST_ENABLE) > 0;
            if (IsEnable && !bEnable)
            {
                Channel.Enable(Axis);
                Channel.WaitMotorEnabled(Axis, 1, timeout);
            }
            else if (bEnable && !IsEnable)
                Channel.Disable(Axis);
            return 0;
        }

        public override void SetVelocity(double velocity)
        {
            Axis axis = (Axis)AxisNum;
            Channel.SetVelocity(axis, velocity);
        }

        public override void StopAxis()
        {
            if (!Channel.IsConnected) return;
            if (AxisNum < 0) return;
            Axis Axis = (Axis)AxisNum;
            Channel.Halt(Axis);

            Channel.StopBuffer((ProgramBuffer)HomeBufferIndex);
        }
        public override void WaitMotion(int timeout)
        {
            Axis axis = (Axis)AxisNum;
            Channel.WaitMotionEnd(axis, timeout);
        }
    }
}
