
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Turret;
using JZNB.AOI.Model.DbModel.Base;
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
        /// 获取指定类型的转塔对象
        /// </summary>
        MFTurret? GetTurret(CameraType cameraType);
        /// <summary>
        /// 获取所有转塔对象
        /// </summary>
        List<MFTurret> GetAllTurrets();

        /// <summary>
        /// 判断指定的转塔是否存在
        /// </summary>
        /// <param name="cameraType"></param>
        /// <returns></returns>
        bool HasTurret(CameraType cameraType);
        /// <summary>
        /// 连接指定转塔
        /// </summary>
        /// <param name="cameraType"></param>
        /// <returns></returns>
        bool Connect(CameraType cameraType);

        /// <summary>
        /// 断开指定转塔
        /// </summary>
        /// <param name="cameraType"></param>
        /// <returns></returns>
        bool Disconnect(CameraType cameraType);
        /// <summary>
        /// 连接所有已启用的转塔
        /// </summary>
        void ConnectAll();

        /// <summary>
        /// 断开所有转塔
        /// </summary>
        void DisconnectAll();
    }
}
