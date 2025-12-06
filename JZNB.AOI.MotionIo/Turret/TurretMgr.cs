using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.MotionIo.Motion;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;
using static JZNB.AOI.Model.Turret.TurretParam;

namespace JZNB.AOI.MotionIo.Turret
{
    public class TurretMgr
    {
        #region 单例
        private static readonly Lazy<TurretMgr> _instance =
           new(() => new TurretMgr(), LazyThreadSafetyMode.ExecutionAndPublication);

        public static TurretMgr Instance = _instance.Value;

        #endregion

        /// <summary>
        /// 转塔列表
        /// </summary>
        public List<ITurret> m_listTurret = new List<ITurret>();

        private string LogModule => "Turret";


        public void Init()
        {
            TurretParam();
        }
        public void TurretParam()
        {
            string baseDirectory = AppDomain.CurrentDomain.BaseDirectory; // 程序运行目录
            string relativePath = @"Config/TurretParamConfig.xml";
            string configFullPath = Path.GetFullPath(Path.Combine(baseDirectory, relativePath));
            XmlSerializer serializer = new XmlSerializer(typeof(TurretParamConfig));// 创建 XmlSerializer
            TurretParamConfig turretParam = new TurretParamConfig();
            if (!System.IO.File.Exists(configFullPath))
            {
                turretParam.TurretConfigList.Add(new TurretParam());
                // 序列化到文件
                using (TextWriter writer = new StreamWriter(configFullPath))
                {
                    serializer.Serialize(writer, turretParam);
                }
            }
            else
            {
                Encoding encoding = Encoding.UTF8;

                // 读取并反序列化文件
                using (StreamReader reader = new StreamReader(configFullPath, encoding))
                {
                    turretParam = (TurretParamConfig)serializer.Deserialize(reader);

                }
            }

            foreach (var param in turretParam.TurretConfigList)
            {
                Assembly assembly = Assembly.GetAssembly(typeof(ITurret));
                string strClassName = $"JZNB.AOI.MotionIo.Turret.{param.TurretBrand}Turret";
                Type card = assembly.GetType(strClassName);
                if (card == null)
                {
                    throw new Exception(string.Format("物镜切换器{0}找不到可用的封装类" + param.TurretBrand.ToString()));
                }
                else
                {
                    object[] obj = { param };
                    m_listTurret.Add(System.Activator.CreateInstance(card, obj) as ITurret);
                }
            }
        }
        
        /// <summary>
        ///获取对象
        /// </summary>
        /// <param name="nAxisNo"></param>
        /// <returns></returns>
        public ITurret GetMotionCard(ETurretBrand brand)
        {
            foreach (ITurret m in m_listTurret)
            {
                if (m.m_TurretParam.TurretBrand == brand)
                    return m;
            }
            string str1 = $"转塔加载{brand}错误,无法找到对应的品牌";
            LogService.Instance.Warn(str1, LogModule);
            return null;
        }

        /// <summary>
        /// 获取转塔参数
        /// </summary>
        /// <param name="brand"></param>
        /// <returns></returns>
        public TurretParam GetTurretParam(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return new TurretParam();
            return pTurret.m_TurretParam;

        }


        public bool Connect(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return false;
            bool result = pTurret.Connect();
            return result;
        }

        public void Disconnect(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return;
            pTurret.Disconnect();

        }

        /// <summary>
        /// 使能
        /// </summary>
        public void Enable(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return;
            pTurret.Enable();
        }

        /// <summary>
        /// 脱机
        /// </summary>
        public void Free(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return;
            pTurret.Free();
        }
        /// <summary>
        /// 暂停
        /// </summary>
        public void Pause(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return;
            pTurret.Pause();
        }

        /// <summary>
        /// 向正向运动
        /// </summary>
        public void GoHomeHigh(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return;
            pTurret.GoHomeHigh();
        }

        /// <summary>
        /// 当前位置清零
        /// </summary>
        public void SetZero(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return;
            pTurret.SetZero();
        }

        /// <summary>
        /// 自定义回零
        /// </summary>
        public void GoHome(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return;
            pTurret.GoHome();
        }

        /// <summary>
        /// 相对运动
        /// </summary>
        /// <param name="position"></param>
        public void MoveRelative(ETurretBrand brand, long position)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return;
            pTurret.MoveRelative(position);
        }

        /// <summary>
        /// 绝对运动
        /// </summary>
        /// <param name="position"></param>
        public void MoveAbsolute(ETurretBrand brand, long position)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return;
            pTurret.MoveAbsolute(position);
        }


        /// <summary>
        /// 读取错误码
        /// </summary>
        /// <returns></returns>
        public ushort ReadErrorCode(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return 0;
            return pTurret.ReadErrorCode();
        }

        /// <summary>
        /// 读取实时位置
        /// </summary>
        /// <returns></returns>
        public long ReadPosition(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return 0;
            return pTurret.ReadPosition();
        }

        /// <summary>
        /// 读取目标位置
        /// </summary>
        /// <returns></returns>
        public long ReadPositionSet(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return 0;
            return pTurret.ReadPositionSet();
        }

        /// <summary>
        /// 读取实时速度
        /// </summary>
        /// <returns></returns>
        public double ReadSpeed(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return 0;
            return pTurret.ReadSpeed();
        }

        /// <summary>
        /// 设置启动速度
        /// </summary>
        /// <param name="rpm"></param>
        public void SetStartVelocity(ETurretBrand brand, double rpm)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return;
            pTurret.SetStartVelocity(rpm);
        }
        /// <summary>
        ///  设置回零速度
        /// </summary>
        /// <param name="filterValue"></param>
        public void SetVelocityFilter(ETurretBrand brand, ushort filterValue)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return;
            pTurret.SetVelocityFilter(filterValue);
        }

        /// <summary>
        /// 设置运行速度
        /// </summary>
        /// <param name="rpm"></param>
        public void SetVelocity(ETurretBrand brand, double rpm)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return;
            pTurret.SetVelocity(rpm);
        }
        /// <summary>
        /// 等待运动完成
        /// </summary>
        public void WaitMove(ETurretBrand brand)
        {
            ITurret pTurret = GetMotionCard(brand);
            if (pTurret == null) return;
            pTurret.WaitMove();
        }

    }
}
