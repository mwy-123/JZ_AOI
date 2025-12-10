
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
        /// 红外相机转塔
        /// </summary>
        MFTurret RedMFTurret { get; set; }
        /// <summary>
        /// 可见光相机转塔
        /// </summary>
        MFTurret VisibleMFTurret { get; set; }

        /// <summary>
        /// 设置所有转塔
        /// </summary>
        /// <param name="redMFTurret"></param>
        /// <param name="visibleMFTurret"></param>
        void SetAllTurret(MFTurret redMFTurret, MFTurret visibleMFTurret);

    }
}
