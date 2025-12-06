using ACS.SPiiPlusNET;
using JZNB.AOI.MotionIo.Motion;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xaml;
using System.Xml;

namespace JZNB.AOI.MotionIo.Io
{
    public struct IoInfo
    {
        /// <summary>
        /// 卡号
        /// </summary>
        public int nCardId;
        /// <summary>
        /// IO位
        /// </summary>
        public int nBit;
        /// <summary>
        /// 显示序号
        /// </summary>
        public string strShowIndex;
        /// <summary>
        /// IO名称
        /// </summary>
        public string strIoName;
    }


    public class IoMgr
    {

        #region 单例
        private static readonly Lazy<IoMgr> _instance =
           new(() => new IoMgr(), LazyThreadSafetyMode.ExecutionAndPublication);

        public static IoMgr Instance = _instance.Value;

        #endregion

        /// <summary>
        /// IO卡类指针向量
        /// </summary>
        public List<IIoControl> m_listCard = new List<IIoControl>();
        /// <summary>
        /// IO板卡属性
        /// </summary>
        private static string[] m_strIoCard = { "卡号", "卡类型" };
        /// <summary>
        /// IO板卡点位属性
        /// </summary>
        private static string[] m_strIoItem = { "卡号", "显示序号", "点序号", "点位名称" };
        /// <summary>
        /// IO输入点名称与点位映射
        /// </summary>
        public Dictionary<string, IoInfo> m_dicIn = new Dictionary<string, IoInfo>();
       
        /// <summary>
        /// IO输出点名称与点位映射         
        /// </summary>
        public Dictionary<string, IoInfo> m_dicOut = new Dictionary<string, IoInfo>();



        /// <summary>
        /// 读所有输入信号
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <returns></returns>
        public int ReadAllInputs(int nCardID)
        {
            if (nCardID > m_listCard.Count)
                return 0;
            return m_listCard.ElementAt(nCardID - 1).ReadAllInputs(nCardID);
        }

        /// <summary>
        /// 读取指定卡的输入位状态
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">Io位</param>
        /// <returns></returns>
        public bool ReadInputBit(int nCardID, int nBit)
        {
            if (nCardID > m_listCard.Count)
                return false;
            return m_listCard.ElementAt(nCardID - 1).ReadInputBit(nBit) == 0;
        }

        /// <summary>
        /// 读取卡所有输出信号
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <returns></returns>
        public bool ReadAllOutputs(int nCardID)
        {
            if (nCardID > m_listCard.Count)
                return false;
            return m_listCard.ElementAt(nCardID - 1).ReadAllOutputs(nCardID) == 0;
        }
        /// <summary>
        /// 读取指定卡的输出位状态
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">Io位</param>
        /// <returns></returns>
        public bool ReadOutputBit(int nCardID, int nBit)
        {
            if (nCardID > m_listCard.Count)
                return false;
            
            return m_listCard.ElementAt(nCardID - 1).ReadOutputBit(nBit) == 0;
        }

    
        /// <summary>
        /// 设置单个输出点
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">Io位</param>
        /// <param name="nValue">写入值</param>
        /// <returns></returns>
        public bool WriteOutputBit(int nCardID, int nBit, int nValue)
        {
            if (nCardID > m_listCard.Count)
                return false;
            return m_listCard.ElementAt(nCardID - 1).WriteOutputBit(nBit, nValue);
        }
        /// <summary>
        ///读取系统配置文件里的IO板卡信息
        /// </summary>
        /// <param name="doc"></param>
        public void ReadCfgFromXml()
        {
            string baseDirectory = AppDomain.CurrentDomain.BaseDirectory; // 程序运行目录
            string relativePath = @"config/AxisConfig.xml";
            string configFullPath = Path.GetFullPath(Path.Combine(baseDirectory, relativePath));
            if (!File.Exists(configFullPath))
            {
                return;
            }
            XmlDocument doc = new XmlDocument();
            doc.Load(configFullPath);
            m_listCard.Clear();
            XmlNodeList xnl = doc.SelectNodes("/Motion/" + "IoCard");
            if (xnl.Count > 0)
            {
                xnl = xnl.Item(0).ChildNodes;
                if (xnl.Count > 0)
                {
                    foreach (XmlNode xn in xnl)
                    {
                        if (xn.NodeType == XmlNodeType.Element)
                        {
                            XmlElement xe = (XmlElement)xn;

                            string strCardNo = xe.GetAttribute(m_strIoCard[0]).Trim();
                            string strName = xe.GetAttribute(m_strIoCard[1]).Trim();

                            AddCard(strName, Convert.ToInt32(strCardNo));
                        }
                    }
                }
            }
            ReadIoCfgFromXml(doc, true);
            ReadIoCfgFromXml(doc, false);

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
                        string strShow= xe.GetAttribute(m_strIoItem[1]).Trim();
                        string strIndex = xe.GetAttribute(m_strIoItem[2]).Trim();
                        string strName = xe.GetAttribute(m_strIoItem[3]).Trim();

                        int nCard = Convert.ToInt32(strCardNo);
                        int nIndex = Convert.ToInt32(strIndex);

                        if (strName != string.Empty)
                        {
                            try
                            {
                                if (bIn)
                                {
                                    IoInfo ioInfo = new IoInfo() {
                                    nCardId= nCard,
                                    nBit= nIndex,
                                    strShowIndex= strShow,
                                    strIoName= strName,
                                    };
                                    m_dicIn.Add(strName, ioInfo);
                                }
                                else
                                {
                                    IoInfo ioInfo = new IoInfo()
                                    {
                                        nCardId = nCard,
                                        nBit = nIndex,
                                        strShowIndex = strShow,
                                        strIoName = strName,
                                    };
                                    m_dicOut.Add(strName, ioInfo);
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
        private void AddCard(string strName, int nCardNo)
        {
            Assembly assembly = Assembly.GetAssembly(typeof(IIoControl));
            string strClassName = $"JZNB.AOI.MotionIo.Io.{strName}.{strName}IoControl" ;
            Type card = assembly.GetType(strClassName);
            if (card == null)
            {
                throw new Exception(string.Format("IO卡{0}找不到可用的封装类，请确认motionio.dll是否正确或配置错误?" + strName));
            }
            else
            {
                object[] obj = { nCardNo, strName };
                m_listCard.Add(System.Activator.CreateInstance(card, obj) as IIoControl);
            }
        }
    }
}
