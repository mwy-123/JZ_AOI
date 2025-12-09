
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.Turret;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Turret
{
    public interface ITurretService
    {
        /// <summary>
        /// 是否连接
        /// </summary>
        public bool IsConnected { get; }
        /// <summary>
        ////打开连接
        /// </summary>
        /// <returns></returns>
        bool Connect(TurretInfo param);
        /// <summary>
        ////断开连接
        /// </summary>
        void Disconnect();

        /// <summary>
        /// 使能
        /// </summary>
        public bool Enable();

        /// <summary>
        /// 脱机
        /// </summary>
        public bool Free();
        /// <summary>
        /// 暂停
        /// </summary>
        public bool Pause();

        /// <summary>
        /// 当前位置清零
        /// </summary>
        public bool SetZero();

        /// <summary>
        /// 回零
        /// </summary>
        public bool Home();

        /// <summary>
        /// 相对运动
        /// </summary>
        /// <param name="position"></param>
        public bool MoveRelative(long position);

        /// <summary>
        /// 绝对运动
        /// </summary>
        /// <param name="position"></param>
        public bool MoveAbsolute(long position);

        /// <summary>
        /// 读取实时位置
        /// </summary>
        /// <returns></returns>
        public long ReadPosition();

        /// <summary>
        /// 设置参数
        /// </summary>
        /// <param name="axis"></param>
        /// <param name="axisParams"></param>
        /// <returns></returns>
        bool SetAxisParam(TurretInfo param);

    }
}
