using ACS.SPiiPlusNET;
using JZNB.AOI.Logging;
using JZNB.AOI.MotionIo.Communication;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xml;

namespace JZNB.AOI.MotionIo.Motion
{
    /// <summary>
    /// 轴配置
    /// </summary>
    public struct AxisCfg
    {
        /// <summary>
        /// 轴号，
        /// </summary>
        public int AxisNum;
        /// <summary>
        /// 卡类型
        /// </summary>
        public string AxisBrand;

        /// <summary>
        /// 轴类型
        /// </summary>
        public string AxisType;

        /// <summary>
        /// 回零方式
        /// </summary>
        public int HomeBufferIndex;

        /// <summary>
        /// 最大运行速度
        /// </summary>
        public double dbSpeedMax;

        /// <summary>
        /// 到位误差
        /// </summary>
        public double dbInPosError;

    }
    public class MotionMgr
    {
        #region 单例
        private static readonly Lazy<MotionMgr> _instance =
           new(() => new MotionMgr(), LazyThreadSafetyMode.ExecutionAndPublication);

        public static MotionMgr Instance = _instance.Value;

        #endregion
        /// <summary>
        /// 手动运行安全检查
        /// </summary>
        public event Func<int, bool> ManualMotionCheckEvent;
        /// <summary>
        /// 自动运行安全检查
        /// </summary>
        public event Func<int, bool> AutoMotionCheckEvent;
        /// <summary>
        /// 自动运行安全检查
        /// </summary>
        public event Func<int, bool> HomeMotionCheckEvent;

        private string LogModule => "Motion";

        public enum EnumAxis
        {
            X,
            Y,
            Z,
            T
        }
        /// <summary>
        /// 卡列表
        /// </summary>
        public List<IMotion> m_listCard = new List<IMotion>();
        /// <summary>
        /// 轴名称对应轴号
        /// </summary>
        public Dictionary<string, int> dicAxisIndex = new Dictionary<string, int>();

        /// <summary>
        /// 初始化
        /// </summary>
        public void Init()
        {
            ReadCfgFromXml();
        }

        /// <summary>
        ///得到轴所在的卡对象 
        /// </summary>
        /// <param name="nAxisNo"></param>
        /// <returns></returns>
        public IMotion GetMotionCard(int nAxisNo)
        {
            foreach (IMotion m in m_listCard)
            {
                if (m.AxisNum == nAxisNo)
                    return m;
            }
            string str1 = "轴号索引值{0}错误,无法找到对应的运动控制卡";
            LogService.Instance.Warn(str1, LogModule);
            return null;
        }
        public bool AxisAbsMoveWithVel(int nAxisNo, double tarPos, double MoveVel, bool isAuto = true)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);

            if (pMotion == null) return false;

            //if ((bool)(isAuto ? !AutoMotionCheckEvent?.Invoke(nAxisNo) : !ManualMotionCheckEvent?.Invoke(nAxisNo)))
            //{
            //    LogService.Instance.Warn("轴异常", LogModule);
            //    return false;
            //}
            int result = pMotion.AxisAbsMoveWithVel(tarPos, MoveVel);
            return result == 0;

        }
        public bool AxisRelMoveWithVel(int nAxisNo, double increPos, double MoveVel)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                //UpdateTarget(nAxisNo, MotionMode.AbsMove, dPos, speed);
                int result = pMotion.AxisRelMoveWithVel(increPos, MoveVel);
                return result == 0;
            }
            else
                return false;
        }
        public bool AxisHome(int nAxisNo)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion == null) return false;
            bool result = pMotion.AxisHome();
            return result;

        }
        public bool CheckServoEnable(int nAxisNo)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                //UpdateTarget(nAxisNo, MotionMode.AbsMove, dPos, speed);
                bool result = pMotion.CheckServoEnable();
                return result;
            }
            else
                return false;
        }
        public double GetAcceleration(int nAxisNo)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                double result = pMotion.GetAcceleration();
                return result;
            }
            else
                return 0;
        }
        public double GetAxisComPos(int nAxisNo)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                double result = pMotion.GetAxisComPos();
                return result;
            }
            else
                return 0;
        }
        public double GetAxisEncPos(int nAxisNo)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                double result = pMotion.GetAxisEncPos();
                return result;
            }
            else
                return 0;
        }

        public double GetDeceleration(int nAxisNo)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                double result = pMotion.GetDeceleration();
                return result;
            }
            else
                return 0;
        }

        public double GetJerk(int nAxisNo)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                double result = pMotion.GetJerk();
                return result;
            }
            else
                return 0;
        }

        public double GetKillDeceleration(int nAxisNo)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                double result = pMotion.GetKillDeceleration();
                return result;
            }
            else
                return 0;
        }

        public double GetVelocity(int nAxisNo)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                double result = pMotion.GetVelocity();
                return result;
            }
            else
                return 0;
        }

        public bool JogMove(int nAxisNo, double vel)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                pMotion.JogMove(vel);
                return true;
            }
            else
                return false;

        }

        public bool RefreshAxisStatus(int nAxisNo)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                bool result = pMotion.RefreshAxisStatus();
                return result;
            }
            else
                return false;
        }

        public bool SetAcceleration(int nAxisNo, double v)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                pMotion.SetAcceleration(v);
                return true;
            }
            else
                return false;
        }

        public bool SetAxisComPos(int nAxisNo, double pos)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                pMotion.SetAxisComPos(pos);
                return true;
            }
            else
                return false;
        }

        public bool SetAxisEncPos(int nAxisNo, double pos)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                pMotion.SetAxisEncPos(pos);
                return true;
            }
            else
                return false;
        }

        public bool SetDeceleration(int nAxisNo, double v)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                pMotion.SetDeceleration(v);
                return true;
            }
            else
                return false;
        }

        public bool SetJerk(int nAxisNo, double v)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                pMotion.SetJerk(v);
                return true;
            }
            else
                return false;
        }

        public bool SetKillDeceleration(int nAxisNo, double v)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                pMotion.SetKillDeceleration(v);
                return true;
            }
            else
                return false;

        }
        public bool RefreshAxisStatus(int nAxisNo, double v)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                pMotion.RefreshAxisStatus();
                return true;
            }
            else
                return false;

        }

        public bool SetPosComOutAndMovWiVel(int nAxisNo, double plTime, double startPos, double endPos, double interval, double Vel, int outpuIndex = 0)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                pMotion.SetPosComOutAndMovWiVel(plTime, startPos, endPos, interval, Vel, outpuIndex);
                return true;
            }
            else
                return false;

        }

        public bool SetServoEnable(int nAxisNo, bool IsEnable)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                int result = pMotion.SetServoEnable(IsEnable);
                return result == 0;
            }
            else
                return false;
        }

        public bool SetVelocity(int nAxisNo, double velocity)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                pMotion.SetVelocity(velocity);
                return true;
            }
            else
                return false;
        }

        public bool StopAxis(int nAxisNo)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                pMotion.StopAxis();
                return true;
            }
            else
                return false;
        }
        public bool WaitMotion(int nAxisNo, int timeout)
        {
            IMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                pMotion.WaitMotion(timeout);
                return true;
            }
            else
                return false;
        }




        // <summary>
        /// 属性项
        /// </summary>
        public string[] m_strMotionCard = { "轴号", "卡类型", "轴类型", "回零方式", "最大运行速度", "到位误差" };
        /// <summary>
        ///读取系统配置文件里的运动卡信息 
        /// </summary>
        /// <param name="doc"></param>
        public void ReadCfgFromXml()
        {
            string baseDirectory = AppDomain.CurrentDomain.BaseDirectory; // 程序运行目录
            string relativePath = @"Config/AxisConfig.xml";
            string configFullPath = Path.GetFullPath(Path.Combine(baseDirectory, relativePath));
            XmlDocument doc = new XmlDocument();
            doc.Load(configFullPath);
            m_listCard.Clear();
            dicAxisIndex.Clear();
            XmlNodeList xnl = doc.SelectNodes("/Motion/" + "Axis");
            if (xnl.Count > 0)
            {
                xnl = xnl.Item(0).ChildNodes;
                if (xnl.Count > 0)
                {
                    foreach (XmlNode xn in xnl)
                    {
                        XmlElement xe = (XmlElement)xn;
                        int nAxisNo = Convert.ToInt32(xe.GetAttribute(m_strMotionCard[0]));
                        string strAxisBrand = xe.GetAttribute(m_strMotionCard[1]);
                        string strAxisType = xe.GetAttribute(m_strMotionCard[2]);
                        int nHome = Convert.ToInt32(xe.GetAttribute(m_strMotionCard[3]));
                        double dbSpeedMax = Convert.ToDouble(xe.GetAttribute(m_strMotionCard[4]));
                        double dbInPosError = Convert.ToDouble(xe.GetAttribute(m_strMotionCard[5]));

                        AddCard(strAxisBrand, nAxisNo, strAxisType, nHome);
                    }
                }
            }
        }
        private void AddCard(string strCardName, int nAxisNo, string strAxisName, int nHomeBufferIndex)
        {
            Assembly assembly = Assembly.GetAssembly(typeof(IMotion));
            string strClassName = $"JZNB.AOI.MotionIo.Motion.{strCardName}.{strCardName}Motion";
            Type card = assembly.GetType(strClassName);
            if (card == null)
            {
                throw new Exception(string.Format("运动控制卡{0}找不到可用的封装类，请确认motionio.dll是否正确或配置错误?" + strCardName));
            }
            else
            {
                object[] obj = { nAxisNo, strAxisName, nHomeBufferIndex,strCardName };
                m_listCard.Add(System.Activator.CreateInstance(card, obj) as IMotion);
                dicAxisIndex.Add(strAxisName, nAxisNo);
            }
        }
    }
}
