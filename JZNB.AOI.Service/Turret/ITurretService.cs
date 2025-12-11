
using JZNB.AOI.Common;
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

    }
}
