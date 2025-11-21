using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Manual.Turret
{
    public class TurretParamConfig
    {
        /// <summary>
        /// 创建一个默认的转塔
        /// </summary>
        /// <returns></returns>
        public static TurretParamConfig CreateADefaultTurrentInstance()
        {
            TurretParamConfig cfg = new TurretParamConfig();
            TurretParam turret = new TurretParam();

            turret.ListLensInfo.Add(new TurretLensInfo()
            {
                LensIndex = 1,
                LensID = EnumLensId.Lens_2X,
                Enable = true
            });

            turret.ListLensInfo.Add(new TurretLensInfo()
            {
                LensIndex = 2,
                LensID = EnumLensId.Lens_5X,
                Enable = true
            });

            turret.ListLensInfo.Add(new TurretLensInfo()
            {
                LensIndex = 3,
                LensID = EnumLensId.Lens_7Dot5X,
                Enable = true
            });

            turret.ListLensInfo.Add(new TurretLensInfo()
            {
                LensIndex = 4,
                LensID = EnumLensId.Lens_10X,
                Enable = true
            });

            turret.ListLensInfo.Add(new TurretLensInfo()
            {
                LensIndex = 5,
                LensID = EnumLensId.Lens_20X,
                Enable = true
            });

            cfg.TurretConfigList.Add(turret);

            return cfg;
        }

        public List<TurretParam> TurretConfigList
        {
            get;
            set;
        } = new List<TurretParam>();


    }
}
