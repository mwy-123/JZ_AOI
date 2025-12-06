using JZNB.AOI.Model.Turret;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.MotionIo.Turret
{
    public interface ITurret
    {
        ///<summary>
        /// 是否连接
        /// </summary>
        bool IsConnected { get; }
        /// <summary>
        /// 转塔参数
        /// </summary>
        TurretParam m_TurretParam { get; }
        /// <summary>
        ////打开连接
        /// </summary>
        /// <returns></returns>
        bool Connect();
        /// <summary>
        ////断开连接
        /// </summary>
        void Disconnect();

        /// <summary>
        /// 使能
        /// </summary>
        public void Enable();

        /// <summary>
        /// 脱机
        /// </summary>
        public void Free();
        /// <summary>
        /// 暂停
        /// </summary>
        public void Pause();

        /// <summary>
        /// 向正向运动
        /// </summary>
        public void GoHomeHigh();

        /// <summary>
        /// 当前位置清零
        /// </summary>
        public void SetZero();

        /// <summary>
        /// 自定义回零
        /// </summary>
        public void GoHome();

        /// <summary>
        /// 相对运动
        /// </summary>
        /// <param name="position"></param>
        public void MoveRelative(long position);

        /// <summary>
        /// 绝对运动
        /// </summary>
        /// <param name="position"></param>
        public void MoveAbsolute(long position);


        /// <summary>
        /// 读取错误码
        /// </summary>
        /// <returns></returns>
        public ushort ReadErrorCode();

        /// <summary>
        /// 读取实时位置
        /// </summary>
        /// <returns></returns>
        public long ReadPosition();

        /// <summary>
        /// 读取目标位置
        /// </summary>
        /// <returns></returns>
        public long ReadPositionSet();

        /// <summary>
        /// 读取实时速度
        /// </summary>
        /// <returns></returns>
        public double ReadSpeed();

        /// <summary>
        /// 设置启动速度
        /// </summary>
        /// <param name="rpm"></param>
        public void SetStartVelocity(double rpm);
        /// <summary>
        ///  设置回零速度
        /// </summary>
        /// <param name="filterValue"></param>
        public void SetVelocityFilter(ushort filterValue);

        /// <summary>
        /// 设置运行速度
        /// </summary>
        /// <param name="rpm"></param>
        public void SetVelocity(double rpm);
        /// <summary>
        /// 等待运动完成
        /// </summary>
        public void WaitMove();

    }
}
