using ACS.SPiiPlusNET;
using JZ.AOI.Modules.Manual.MotionIO;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Channels;
using System.Threading.Tasks;
using System.Windows;
using System.Xml;

namespace JZNB.AOI.Manual.MotionIO
{
    public class IoMgr
    {

        #region 单例
        private static IoMgr _manager = new IoMgr();
        public static IoMgr GetHandler()
        {
            return _manager;
        }
        #endregion

        /// <summary>
        /// IO卡类指针向量
        /// </summary>
        public List<AIoCtrl> m_listCard = new List<AIoCtrl>();
        /// <summary>
        /// IO板卡属性
        /// </summary>
        private static string[] m_strIoCard = { "卡序号", "卡号", "卡类型" };
        /// <summary>
        /// IO板卡点位属性
        /// </summary>
        private static string[] m_strIoItem = { "卡序号", "点序号", "点位名称" };
        /// <summary>
        /// IO输入点名称与点位映射
        /// </summary>
        public Dictionary<string, string> m_dicIn = new Dictionary<string, string>();
        /// <summary>
        /// IO输出点名称与点位映射         
        /// </summary>
        public Dictionary<string, string> m_dicOut = new Dictionary<string, string>();

        public bool ReadIOIn(int nCardIndex, int cardId)
        {
            if (nCardIndex > m_listCard.Count)
                return false;
            return m_listCard.ElementAt(nCardIndex - 1).ReadIOIn(nCardIndex) == 0;
        }

        /// <summary>
        /// 读取指定卡的输入位状态
        /// </summary>
        /// <param name="nCardIndex"></param>
        /// <param name="nIndex"></param>
        /// <returns></returns>
        public bool ReadIoInBit(int nCardIndex, int nIndex)
        {
            if (nCardIndex > m_listCard.Count)
                return false;
            return m_listCard.ElementAt(nCardIndex - 1).ReadIoInBit(nIndex) == 0;
        }

        public  bool ReadIOOut(int nCardIndex, int cardId)
        {
            if (nCardIndex > m_listCard.Count)
                return false;
            return m_listCard.ElementAt(nCardIndex - 1).ReadIOOut(nCardIndex) == 0;
        }
        /// <summary>
        /// 读取指定卡的输出位状态
        /// </summary>
        /// <param name="nCardIndex"></param>
        /// <param name="nIndex"></param>
        /// <returns></returns>
        public bool ReadIoOutBit(int nCardIndex, int nIndex)
        {
            if (nCardIndex > m_listCard.Count)
                return false;
            return m_listCard.ElementAt(nCardIndex - 1).ReadIoOutBit(nIndex) == 0;
        }

        public bool WriteIoBit(int nCardIndex, int nIndex, int bBit)
        {
            if (nCardIndex > m_listCard.Count)
                return false;
            return m_listCard.ElementAt(nCardIndex - 1).WriteIoBit(nIndex, bBit);
        }
        /// <summary>
        ///读取系统配置文件里的IO板卡信息
        /// </summary>
        /// <param name="doc"></param>
        public void ReadCfgFromXml()
        {
            //string baseDirectory = AppDomain.CurrentDomain.BaseDirectory; // 程序运行目录
            //string relativePath = @"Config/AxisConfig.xml";
            //string configFullPath = Path.GetFullPath(Path.Combine(baseDirectory, relativePath));
            //XmlDocument doc = new XmlDocument();
            //doc.Load(configFullPath);
            //m_listCard.Clear();
            //XmlNodeList xnl = doc.SelectNodes("/Motion/" + "IoCard");
            //if (xnl.Count > 0)
            //{
            //    xnl = xnl.Item(0).ChildNodes;
            //    if (xnl.Count > 0)
            //    {
            //        foreach (XmlNode xn in xnl)
            //        {
            //            if (xn.NodeType == XmlNodeType.Element)
            //            {
            //                XmlElement xe = (XmlElement)xn;

            //                string strIndex = xe.GetAttribute(m_strIoCard[0]).Trim();
            //                string strNo = xe.GetAttribute(m_strIoCard[1]).Trim();
            //                string strName = xe.GetAttribute(m_strIoCard[2]).Trim();

            //                AddCard(strName, Convert.ToInt32(strIndex), Convert.ToInt32(strNo));
            //            }
            //        }
            //    }
            //}
            //ReadIoCfgFromXml(doc, true);
            //ReadIoCfgFromXml(doc, false);
            
        }
        /// <summary>
        ///读取系统配置文件里IO输入输出点配置 
        /// </summary>
        /// <param name="doc"></param>
        /// <param name="bIn"></param>
        private void ReadIoCfgFromXml(XmlDocument doc, bool bIn)
        {
            if (bIn)
            {
                m_dicIn.Clear();
            }
            else
            {
                m_dicOut.Clear();
            }

            XmlNodeList xnl = doc.SelectNodes("/Motion/" + (bIn ? "IoIn" : "IoOut"));
            if (xnl.Count > 0)
            {
                xnl = xnl.Item(0).ChildNodes;
                if (xnl.Count > 0)
                {
                    foreach (XmlNode xn in xnl)
                    {
                        XmlElement xe = (XmlElement)xn;

                        string strCardNo = xe.GetAttribute(m_strIoItem[0]).Trim();
                        string strIndex = xe.GetAttribute(m_strIoItem[1]).Trim();
                        string strName = xe.GetAttribute(m_strIoItem[2]).Trim();
                       
                        int nCard = Convert.ToInt32(strCardNo);
                        int nIndex = Convert.ToInt32(strIndex);

                        if (strName != string.Empty)
                        {
                            try
                            {
                                if (bIn)
                                {
                                    m_dicIn.Add(strName, strCardNo + "."+ strIndex);
                                    
                                }
                                else
                                {
                                    m_dicOut.Add(strName, strCardNo + "." + strIndex);
                                    
                                }
                            }
                            catch (Exception e)
                            {
                                MessageBox.Show("名称:" + strName + "\r\n" + e.ToString(), strName);
                            }
                        }
                        //if (nCard - 1 < m_listCard.Count)
                        //{
                        //    string[] strArray;
                        //    if (bIn)
                        //        strArray = m_listCard.ElementAt(nCard - 1).m_strArrayIn;
                        //    else
                        //        strArray = m_listCard.ElementAt(nCard - 1).m_strArrayOut;
                        //    if (nIndex - 1 < strArray.Length)
                        //    {
                        //        strArray[nIndex - 1] = strName;
                        //    }
                        //    else
                        //    {
                        //        string str = string.Format("配置文件Io点配置出错,卡号{0}, IO点{1}", nCard, nIndex);
                        //        //MessageBox.Show(str);
                        //    }
                        //}
                    }
                }
            }
        }
        /// <summary>
        /// 根据板卡名字动态加载对应的板卡类
        /// </summary>
        /// <param name="strName"></param>
        /// <param name="nIndex"></param>
        /// <param name="nCardNo"></param>
        private void AddCard(string strName, int nIndex, int nCardNo)
        {
            Assembly assembly = Assembly.GetAssembly(typeof(AIoCtrl));
            string strClassName = "JZNB.AOI.Manual.MotionIO.IoCtrl_" + strName;
            Type card = assembly.GetType(strClassName);
            if (card == null)
            {
                throw new Exception(string.Format("IO卡{0}找不到可用的封装类，请确认motionio.dll是否正确或配置错误?" + strName));
            }
            else
            {
                object[] obj = { nIndex, nCardNo };
                m_listCard.Add(System.Activator.CreateInstance(card, obj) as AIoCtrl);
            }
        }
    }
}
