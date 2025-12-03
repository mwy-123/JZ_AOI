using JZNB.AOI.MotionIo.Communication;
using JZNB.AOI.MotionIo.Io;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.MotionIo
{
    public class IoControlService : IIoControlService
    {
        public bool IsConnected => ACSCommunicationCore.Instance?.IsConnected ?? false;
        private string LogModule => "IoControl";
        /// <summary>
        /// 读所有输入信号
        /// </summary>
        /// <param name="nCardID"></param>
        /// <returns></returns>
        public int ReadAllInputs(int nCardID)
        {
            return IoMgr.Instance.ReadAllInputs(nCardID);
        }

        /// <summary>
        /// 读取指定卡的输入位状态
        /// </summary>
        /// <param name="nCardID"></param>
        /// <param name="nBit"></param>
        /// <returns></returns>
        public bool ReadInputBit(int nCardID, int nBit)
        {
            return IoMgr.Instance.ReadInputBit(nCardID, nBit);
        }

        /// <summary>
        /// 读取指定卡的输入位状态
        /// </summary>
        /// <param name="strIoName">io名</param>
        /// <returns></returns>
        public bool ReadInputBit(string strIoName)
        {
            int nCardID, nBit;
            nCardID = IoMgr.Instance.m_dicIn[strIoName].nCardId;
            nBit = IoMgr.Instance.m_dicIn[strIoName].nBit;
            return ReadInputBit(nCardID, nBit);
        }

        /// <summary>
        /// 读取卡所有输出信号
        /// </summary>
        /// <param name="nCardID"></param>
        /// <returns></returns>
        public bool ReadAllOutputs(int nCardID)
        {
            return IoMgr.Instance.ReadAllOutputs(nCardID);
        }
        /// <summary>
        /// 读取指定卡的输出位状态
        /// </summary>
        /// <param name="nCardID"></param>
        /// <param name="nBit"></param>
        /// <returns></returns>
        public bool ReadOutputBit(int nCardID, int nBit)
        {
            return IoMgr.Instance.ReadOutputBit(nCardID, nBit);
        }
        /// <summary>
        /// 设置单个输出点
        /// </summary>
        /// <param name="nCardIndex"></param>
        /// <param name="nIndex"></param>
        /// <param name="bBit"></param>
        /// <returns></returns>
        public bool WriteOutputBit(int nCardID, int nBit, bool bValue)
        {
            int nValue = bValue ? 1 : 0;
            return IoMgr.Instance.WriteOutputBit(nCardID, nBit, nValue);
        }
        /// <summary>
        /// 设置单个输出点
        /// </summary>
        /// <param name="strIoName"></param>
        /// <param name="bBit"></param>
        /// <returns></returns>
        public bool WriteOutputBit(string strIoName, bool bValue)
        {
            int nCardID, nBit;
            nCardID = IoMgr.Instance.m_dicOut[strIoName].nCardId;
            nBit = IoMgr.Instance.m_dicOut[strIoName].nBit;
            return WriteOutputBit(nCardID, nBit, bValue);
        }
    }
}
