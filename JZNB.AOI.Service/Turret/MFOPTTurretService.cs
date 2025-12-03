using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.MotionIo.Turret;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Turret
{
    public class MFOPTTurretService : ITurretService
    {

        TurretParam.ETurretBrand brand = TurretParam.ETurretBrand.MFOPT;


        /// <summary>
        /// 转塔参数
        /// </summary>
        public TurretParam m_TurretParam => TurretMgr.Instance.GetTurretParam(brand);

        /// <summary>
        /// 连接
        /// </summary>
        /// <returns></returns>
        public bool Connect() => TurretMgr.Instance.Connect(brand);


        /// <summary>
        /// 断开
        /// </summary>
        public void Disconnect() => TurretMgr.Instance.Disconnect(brand);

        /// <summary>
        /// 使能
        /// </summary>
        public void Enable() => TurretMgr.Instance.Enable(brand);

        /// <summary>
        /// 脱机
        /// </summary>
        public void Free() => TurretMgr.Instance.Enable(brand);
        /// <summary>
        /// 暂停
        /// </summary>
        public void Pause() => TurretMgr.Instance.Enable(brand);

        /// <summary>
        /// 向正向运动
        /// </summary>
        public void GoHomeHigh() => TurretMgr.Instance.Enable(brand);

        /// <summary>
        /// 当前位置清零
        /// </summary>
        public void SetZero() => TurretMgr.Instance.Enable(brand);

        /// <summary>
        /// 自定义回零
        /// </summary>
        public void GoHome() => TurretMgr.Instance.Enable(brand);

        /// <summary>
        /// 相对运动
        /// </summary>
        /// <param name="position"></param>
        public void MoveRelative(long position) => TurretMgr.Instance.Enable(brand);

        /// <summary>
        /// 绝对运动
        /// </summary>
        /// <param name="position"></param>
        public void MoveAbsolute(long position) => TurretMgr.Instance.Enable(brand);


        /// <summary>
        /// 读取错误码
        /// </summary>
        /// <returns></returns>
        public ushort ReadErrorCode() => TurretMgr.Instance.ReadErrorCode(brand);

        /// <summary>
        /// 读取实时位置
        /// </summary>
        /// <returns></returns>
        public long ReadPosition() => TurretMgr.Instance.ReadPosition(brand);
        /// <summary>
        /// 读取目标位置
        /// </summary>
        /// <returns></returns>
        public long ReadPositionSet() => TurretMgr.Instance.ReadPositionSet(brand);
        /// <summary>
        /// 读取实时速度
        /// </summary>
        /// <returns></returns>
        public double ReadSpeed() => TurretMgr.Instance.ReadSpeed(brand);

        /// <summary>
        /// 设置启动速度
        /// </summary>
        /// <param name="rpm"></param>
        public void SetStartVelocity(double rpm) => TurretMgr.Instance.SetStartVelocity(brand, rpm);
        /// <summary>
        ///  设置回零速度
        /// </summary>
        /// <param name="filterValue"></param>
        public void SetVelocityFilter(ushort filterValue) => TurretMgr.Instance.SetVelocityFilter(brand, filterValue);

        /// <summary>
        /// 设置运行速度
        /// </summary>
        /// <param name="rpm"></param>
        public void SetVelocity(double rpm) => TurretMgr.Instance.SetVelocity(brand, rpm);
        /// <summary>
        /// 等待运动完成
        /// </summary>
        public void WaitMove() => TurretMgr.Instance.WaitMove(brand);

    }
}
