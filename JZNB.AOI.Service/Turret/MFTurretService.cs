using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.Turret;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Printing;
using System.Runtime.Intrinsics.Arm;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Turret
{
    public class MFTurretService : ITurretService
    {
        /// <summary>
        /// 红外相机转塔
        /// </summary>
        public MFTurret? RedMFTurret { get; set; }
        /// <summary>
        /// 可见光相机转塔
        /// </summary>
        public MFTurret? VisibleMFTurret { get; set; }
        /// <summary>
        /// 设置所有转塔
        /// </summary>
        /// <param name="redMFTurret">红外相机转塔</param>
        /// <param name="visibleMFTurret">可见光相机转塔</param>
        public void SetAllTurret(MFTurret redMFTurret, MFTurret visibleMFTurret)
        {
            this.RedMFTurret = redMFTurret;
            this.VisibleMFTurret= visibleMFTurret;
        }
    }
}
