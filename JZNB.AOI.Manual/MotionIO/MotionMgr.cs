using ACS.SPiiPlusNET;
using JZ.AOI.Modules.Manual.MotionIO;
using System;
using System.Collections.Generic;
using System.Formats.Tar;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Windows;
using System.Xml;

namespace JZNB.AOI.Manual.MotionIO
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
        private static MotionMgr _manager = new MotionMgr();
        public static MotionMgr GetHandler()
        {
            return _manager;
        }
        #endregion
        /// <summary>
        /// 卡列表
        /// </summary>
        public List<AMotion> m_listCard = new List<AMotion>();
        /// <summary>
        ///得到轴所在的卡对象 
        /// </summary>
        /// <param name="nAxisNo"></param>
        /// <returns></returns>
        public AMotion GetMotionCard(int nAxisNo)
        {
            foreach (AMotion m in m_listCard)
            {
                if (m.AxisNum == nAxisNo)
                    return m;
            }

            string str1 = "轴号索引值{0}错误,无法找到对应的运动控制卡";
            MessageBox.Show(str1);
            //WarningMgr.GetInstance().Error(string.Format("50109, ERR-SSW,轴号索引值{0}错误,无法找到对应的运动控制卡", nAxisNo));
            //WarningManager.GetInstance().Error(ErrorType.Err_System, "GetMotionCard" + nAxisNo, string.Format(str1, nAxisNo));
            return null;
        }
        public bool AxisAbsMoveWithVel(int nAxisNo, double tarPos, double MoveVel)
        {
            AMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                //UpdateTarget(nAxisNo, MotionMode.AbsMove, dPos, speed);
                int result = pMotion.AxisAbsMoveWithVel(tarPos, MoveVel);
                return result == 0;
            }
            else
                return false;
        }
        public bool AxisRelMoveWithVel(int nAxisNo, double increPos, double MoveVel)
        {
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                //UpdateTarget(nAxisNo, MotionMode.AbsMove, dPos, speed);
                bool result = pMotion.AxisHome();
                return result;
            }
            else
                return false;
        }
        public bool CheckServoEnable(int nAxisNo)
        {
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            AMotion pMotion = GetMotionCard(nAxisNo);
            if (pMotion != null)
            {
                pMotion.StopAxis();
                return true;
            }
            else
                return false;
        }
        public bool WaitMotion(int nAxisNo,int timeout)
        {
            AMotion pMotion = GetMotionCard(nAxisNo);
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
            Assembly assembly = Assembly.GetAssembly(typeof(AMotion));
            string strClassName = "JZNB.AOI.Manual.MotionIO.Motion_" + strCardName;
            Type card = assembly.GetType(strClassName);
            if (card == null)
            {
                throw new Exception(string.Format("运动控制卡{0}找不到可用的封装类，请确认motionio.dll是否正确或配置错误?" + strCardName));
            }
            else
            {
                object[] obj = { nAxisNo, strAxisName, nHomeBufferIndex };
                m_listCard.Add(System.Activator.CreateInstance(card, obj) as AMotion);
                AxisMgr.GetHandler().AddAxis(nAxisNo);
            }
        }
    }
}
