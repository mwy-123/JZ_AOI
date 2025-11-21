
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Manual.Turret
{
    public class TurretMgr
    {
        #region 单例
        private static TurretMgr _manager = new TurretMgr();
        public static TurretMgr GetHandler()
        {
            return _manager;
        }
        #endregion
        ITurret turret = null;
        public void Init()
        {
            foreach (var item in TurretParam().TurretConfigList)
            {
                if (item.TurretBrand == TurretBrand.Mitutoyo)
                {
                    //turret = new MituRevolver(item);
                }
            }
        }
        public ITurret GetTurret()
        {
            return turret;
        }
        public TurretParamConfig TurretParam()
        {
            string baseDirectory = AppDomain.CurrentDomain.BaseDirectory; // 程序运行目录
            string relativePath = @"config/TurretParamConfig.xml";
            string configFullPath = Path.GetFullPath(Path.Combine(baseDirectory, relativePath));
            if (!System.IO.File.Exists(configFullPath))
            {
                TurretParamConfig areaCameraParam = new TurretParamConfig();
                return areaCameraParam;
            }
            Encoding encoding = Encoding.UTF8;
            string xml = File.ReadAllText(configFullPath, encoding);

            XmlSerializer mySerializer = new XmlSerializer(typeof(TurretParamConfig));
            using (MemoryStream ms = new MemoryStream(encoding.GetBytes(xml)))
            {
                using (StreamReader sr = new StreamReader(ms, encoding))
                {
                    //CameraConfigList = mySerializer.Deserialize(sr) as List<AreaCameraParam>;
                    return (TurretParamConfig)mySerializer.Deserialize(sr);
                }
            }
        }
    }
}
