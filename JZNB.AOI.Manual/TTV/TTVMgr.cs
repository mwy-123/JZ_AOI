using HalconDotNet;
using JZNB.AOI.Manual.Camera;
using STIL_NET;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Manual.TTV
{
    public class TTVMgr
    {
        #region 单例
        public static TTVMgr GetHandler()
        {
            //线程安全写法
            if (_instance == null)
            {
                lock (lockObject)
                {
                    if (_instance == null)
                    {
                        _instance = new TTVMgr();
                    }
                }
            }
            return _instance;
        }
        private static TTVMgr _instance = null;
        private static readonly object lockObject = new object();
        #endregion
        TTV_dll_chr tTV_Dll_Chr;

        public TTVMgr()
        {
            tTV_Dll_Chr = new TTV_dll_chr();
        }

        public bool Open()
        {
            return tTV_Dll_Chr.Open(enSensorType.AUTO_DETECT_MODEL);
        }
        public bool Close()
        {
            return tTV_Dll_Chr.Close();
        }

        public bool SetParameter()
        {
            return tTV_Dll_Chr.SetParameter(0, enTriggerType.NONE, enTriggerSource.TRIGGER_SOURCE_INTERNAL);
        }
        /// <summary>
        /// 开始采集
        /// </summary>
        /// <returns></returns>
        public bool StartAcquisition(bool bIsSingle)
        {
            if (!tTV_Dll_Chr.StartAcquisition())
                return false;

            Thread m_thread = new Thread(new ThreadStart(tTV_Dll_Chr.Execute));
            m_thread.Start();
            tTV_Dll_Chr.DataOutput.Clear();
            while (true)
            {
                if ( tTV_Dll_Chr.DataOutput.Count != 0)
                {
                    tTV_Dll_Chr.EndExecute();
                    break;
                }
                if (tTV_Dll_Chr.IsEndedExecute())
                {
                    break;
                }
                Thread.Sleep(10);
            }
            tTV_Dll_Chr.StopAcquisition();
            return true;
        }

        /// <summary>
        /// 停止采集
        /// </summary>
        /// <returns></returns>
        public bool StopAcquisition()
        {
            return tTV_Dll_Chr.StopAcquisition();
        }

        public List<double> GetData()
        {
            return tTV_Dll_Chr.DataOutput;
        }
    }
}
