using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.MotionIo;
using JZNB.AOI.MotionIo.Communication;
using JZNB.AOI.MotionIo.Motion;
using log4net.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using static JZNB.AOI.MotionIo.Motion.MotionMgr;

namespace JZNB.AOI.Service.MotionIo
{
    public class MotionService : IMotionService
    {
        public bool IsConnected => ACSCommunicationCore.Instance?.IsConnected ?? false;
        private string LogModule => "Motion";
        public int GetAxisIndex(EnumAxis axis)
        {
            return MotionMgr.Instance.dicAxisIndex[axis.ToString()];
        }
        /// <summary>
        /// 伺服使能
        /// </summary>
        /// <param name="bServoOn">使能或断使能</param>
        public void Enable(EnumAxis axis, bool bServoOn)
        {
            MotionMgr.Instance.SetServoEnable(GetAxisIndex(axis), bServoOn);
        }
        /// <summary>
        /// 获取当前轴位置
        /// </summary>
        /// <returns></returns>
        public double GetPosition(EnumAxis axis)
        {
            return MotionMgr.Instance.GetAxisEncPos(GetAxisIndex(axis));
        }
        /// <summary>
        /// 绝对位置移动,以脉冲位置移动
        /// </summary>
        /// <param name="nAxisNo"></param>
        /// <param name="nPos">目标点位单位mm</param>
        /// <param name="nSpeed">速度，运行速度不受系统影响，单位mm/s</param>
        /// <param name="isAuto">自动运行</param>
        /// <returns></returns>
        public bool MoveAbsolute(EnumAxis axis, double nPos, double nSpeed, bool wait = true, bool isAuto = true)
        {
            if (MotionMgr.Instance.AxisAbsMoveWithVel(GetAxisIndex(axis), nPos, nSpeed))
            {
                if (wait)
                {
                    WaitMotion(axis);
                }
                return true;
            }
            else
            {
                MessageBox.Show(" 伺服绝对值运动异常，请检查,检查完成后，点击确认按钮，重新发送运动指令");
                return false;
            }


        }
        /// <summary>
        /// 相对位置移动，以mm位置移动
        /// </summary>
        /// <param name="nAxisNo"></param>
        /// <param name="nPos"></param>
        /// <param name="nSpeed">绝对值速度</param>
        /// <returns></returns>
        public bool MoveRelative(EnumAxis axis, double nPos, double nSpeed, bool wait = true, bool isAuto = true)
        {
            if (MotionMgr.Instance.AxisRelMoveWithVel(GetAxisIndex(axis), nPos, nSpeed))
            {
                if (wait)
                    WaitMotion(axis);
                return true;
            }
            else
            {
                MessageBox.Show($"{axis}：伺服相对运动异常，请检查，确认后重新执行运动指令");
                return false;
            }
        }

        /// <summary>
        /// 回原点
        /// </summary>
        /// <param name="priority">优先级</param>
        /// <param name="timeout">超时时间：0 - 系统时间；-1 - 一直等待</param>
        /// <param name="wait">等待回原完成</param>
        public bool Home(EnumAxis axis, int timeout = -1, bool wait = true)
        {

            while (true)
            {
                if (!MotionMgr.Instance.AxisHome(GetAxisIndex(axis)))
                {
                    LogService.Instance.Warn($"轴{axis}回原点失败", LogModule);
                    return false ;
                }
                if (!wait)
                {
                    return false;
                }
                return true;

            }
        }
        /// <summary>
        /// jog运动
        /// </summary>
        /// <param name="nSpeed"></param>
        public bool Jog(EnumAxis axis, double nSpeed, bool isAuto = true)
        {

            if (MotionMgr.Instance.JogMove(GetAxisIndex(axis), nSpeed))
            {
                return true;
            }
            else
            {
                MessageBox.Show($"{axis}：伺服Jog运动异常，请检查，确认后重新执行运动指令");
                return false;
            }

        }
        /// <summary>
        /// 伺服正常停止
        /// </summary>
        /// <param name="nAxis">轴号</param>
        public void Stop(EnumAxis axis)
        {
            MotionMgr.Instance.StopAxis(GetAxisIndex(axis));

        }
        /// <summary>
        /// 等待轴到位
        /// </summary>
        /// <param name="timeout">超时时间</param>
        public void WaitMotion(EnumAxis axis, int timeout = 10000)
        {
            MotionMgr.Instance.WaitMotion(GetAxisIndex(axis), timeout);
        }

        /// <summary>
        /// 获取轴的状态
        /// </summary>
        /// <returns>状态刷新是否成功</returns>
        public bool RefreshAxisStatus(EnumAxis axis)
        {
           return MotionMgr.Instance.RefreshAxisStatus(GetAxisIndex(axis));
        }
        /// <summary>
        /// 判读指定轴是否已使能
        /// </summary>
        /// <returns>是否使能</returns>
        public bool CheckServoEnable(EnumAxis axis)
        {
            return MotionMgr.Instance.CheckServoEnable(GetAxisIndex(axis));
        }

        /// <summary>
        /// 设置轴的运动速度
        /// </summary>
        /// <param name="velocity">速度值</param>
        public void SetVelocity(EnumAxis axis,double v)
        {
            MotionMgr.Instance.SetVelocity(GetAxisIndex(axis),v);
        }
        /// <summary>
        /// 设置加速度
        /// </summary>
        /// <param name="v">加速度值</param>
        public void SetAcceleration(EnumAxis axis, double v)
        {
            MotionMgr.Instance.SetAcceleration(GetAxisIndex(axis), v);
        }

        /// <summary>
        /// 设置减速度
        /// </summary>
        /// <param name="v">减速度值</param>
        public void SetDeceleration(EnumAxis axis, double v)
        {
            MotionMgr.Instance.SetDeceleration(GetAxisIndex(axis), v);
        }

        /// <summary>
        /// 设置紧急停止减速度
        /// </summary>
        /// <param name="v">紧急停止减速度值</param>
        public void SetKillDeceleration(EnumAxis axis, double v)
        {
            MotionMgr.Instance.SetKillDeceleration(GetAxisIndex(axis), v);
        }

        /// <summary>
        /// 设置曲线运动的速度
        /// </summary>
        /// <param name="v">Jerk值</param>
        public void SetJerk(EnumAxis axis, double v)
        {
            MotionMgr.Instance.SetJerk(GetAxisIndex(axis), v);
        }
        /// <summary>
        /// 所有轴运动到点位，Z轴先运动到安全点（绝对的运动）
        /// </summary>
        /// <param name="pt">点位</param>
        /// <param name="nLimitZ">Z轴先运动点位</param>
        /// <param name="nSpeedpercent">速度</param>
        public void AxisJumpTo(PointInfo point, double nLimitZ, int nSpeedpercent = 100)
        {
            if (point != null)
            {
                MoveAbsolute(EnumAxis.Z, nLimitZ, nSpeedpercent);
                WaitMotion(EnumAxis.Z);
                MoveAbsolute(EnumAxis.X, point.x, nSpeedpercent);
                MoveAbsolute(EnumAxis.Y, point.y, nSpeedpercent);
                MoveAbsolute(EnumAxis.T, point.t, nSpeedpercent);
                WaitMotion(EnumAxis.X);
                WaitMotion(EnumAxis.Y);
                WaitMotion(EnumAxis.T);
                MoveAbsolute(EnumAxis.Z, point.z, nSpeedpercent);
                WaitMotion(EnumAxis.Z);
            }
        }
        /// <summary>
        /// 所有轴一起直接运动到点
        /// </summary>
        /// <param name="point"></param>
        /// <param name="nSpeedpercent"></param>
        /// <param name="isZAxis">是否带Z轴</param>
        /// <param name="wait"></param>

        public void AxisGoTo(PointInfo point, int nSpeedpercent = 100, bool isZAxis = true, bool wait = true)
        {
            if (point == null)
                return;
            if (isZAxis)
                MoveAbsolute(EnumAxis.Z, point.z, nSpeedpercent);
            MoveAbsolute(EnumAxis.X, point.x, nSpeedpercent);
            MoveAbsolute(EnumAxis.Y, point.y, nSpeedpercent);
            MoveAbsolute(EnumAxis.T, point.t, nSpeedpercent);
            if (wait)
            {
                WaitGentryMotion();
            }
        }
        /// <summary>
        /// 等待所有轴运动完成
        /// </summary>
        public void WaitGentryMotion()
        {
            WaitMotion(EnumAxis.Z);
            WaitMotion(EnumAxis.X);
            WaitMotion(EnumAxis.Y);
            WaitMotion(EnumAxis.T);
        }
    }
}
