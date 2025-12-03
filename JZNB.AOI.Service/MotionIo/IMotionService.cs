using JZNB.AOI.Model.MotionIo;
using JZNB.AOI.MotionIo.Motion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static JZNB.AOI.MotionIo.Motion.MotionMgr;

namespace JZNB.AOI.Service.MotionIo
{
    public interface IMotionService
    {
        /// <summary>
        /// 是否连接
        /// </summary>
        public bool IsConnected { get; }
        /// <summary>
        /// 伺服使能
        /// </summary>
        /// <param name="enable">true:使能, false:失能</param>
        void Enable(MotionMgr.EnumAxis axis, bool enable);

        /// <summary>
        /// 获取当前轴位置
        /// </summary>
        /// <returns>当前位置</returns>
        double GetPosition(MotionMgr.EnumAxis axis);

        /// <summary>
        /// 绝对位置移动
        /// </summary>
        /// <param name="targetPos">目标位置(mm)</param>
        /// <param name="speed">速度(mm/s)</param>
        /// <param name="waitForCompletion">是否等待运动完成</param>
        /// <returns>是否成功</returns>
        bool MoveAbsolute(MotionMgr.EnumAxis axis, double targetPos, double speed, bool wait = true, bool isAuto = true);

        /// <summary>
        /// 相对位置移动
        /// </summary>
        /// <param name="increment">移动增量(mm)</param>
        /// <param name="speed">速度(mm/s)</param>
        /// <param name="waitForCompletion">是否等待运动完成</param>
        /// <returns>是否成功</returns>
        bool MoveRelative(MotionMgr.EnumAxis axis, double increment, double speed, bool wait = true, bool isAuto = true);

        /// <summary>
        /// JOG运动
        /// </summary>
        /// <param name="speed">JOG速度(mm/s)</param>
        /// <returns>是否成功</returns>
        bool Jog(MotionMgr.EnumAxis axis, double speed, bool isAuto = true);

        /// <summary>
        /// 回原点
        /// </summary>
        /// <param name="timeout">超时时间(ms), -1表示无限等待</param>
        /// <param name="waitForCompletion">是否等待完成</param>
        /// <returns>是否成功</returns>
        bool Home(MotionMgr.EnumAxis axis, int timeout = -1, bool waitForCompletion = true);

        /// <summary>
        /// 停止运动
        /// </summary>
        void Stop(MotionMgr.EnumAxis axis);

        /// <summary>
        /// 等待轴运动完成
        /// </summary>
        /// <param name="timeout">超时时间(ms)</param>
        void WaitMotion(MotionMgr.EnumAxis axis, int timeout = 10000);
        /// <summary>
        /// 所有轴运动到点位，Z轴先运动到安全点（绝对的运动）
        /// </summary>
        /// <param name="pt">点位</param>
        /// <param name="nLimitZ">Z轴先运动点位</param>
        /// <param name="nSpeedpercent">速度</param>
        void AxisJumpTo(PointInfo point, double nLimitZ, int nSpeedpercent = 100);
        /// <summary>
        /// 所有轴一起直接运动到点
        /// </summary>
        /// <param name="point"></param>
        /// <param name="nSpeedpercent">速度</param>
        /// <param name="isZAxis">是否带Z轴</param>
        /// <param name="wait">是否等待</param>
        void AxisGoTo(PointInfo point, int nSpeedpercent = 100, bool isZAxis = true, bool wait = true);
        /// <summary>
        /// 等待所有轴运动完成
        /// </summary>
        void WaitGentryMotion();
        /// <summary>
        /// 获取轴的状态
        /// </summary>
        /// <returns>状态刷新是否成功</returns>
        bool RefreshAxisStatus(EnumAxis axis);
        /// <summary>
        /// 判读指定轴是否已使能
        /// </summary>
        /// <returns>是否使能</returns>
        bool CheckServoEnable(EnumAxis axis);

        /// <summary>
        /// 设置轴的运动速度
        /// </summary>
        /// <param name="velocity">速度值</param>
        void SetVelocity(EnumAxis axis,double v);
        /// <summary>
        /// 设置加速度
        /// </summary>
        /// <param name="v">加速度值</param>
        void SetAcceleration(EnumAxis axis,double v);

        /// <summary>
        /// 设置减速度
        /// </summary>
        /// <param name="v">减速度值</param>
        void SetDeceleration(EnumAxis axis,double v);

        /// <summary>
        /// 设置紧急停止减速度
        /// </summary>
        /// <param name="v">紧急停止减速度值</param>
        void SetKillDeceleration(EnumAxis axis,double v);

        /// <summary>
        /// 设置曲线运动的速度
        /// </summary>
        /// <param name="v">Jerk值</param>
        void SetJerk(EnumAxis axis,double v);
    }
}
