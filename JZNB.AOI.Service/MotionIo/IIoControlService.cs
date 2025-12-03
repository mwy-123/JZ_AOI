using JZNB.AOI.MotionIo.Io;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.MotionIo
{
    public interface IIoControlService
    {
        public bool IsConnected { get; }


        /// <summary>
        /// 读所有输入信号
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <returns></returns>
        int ReadAllInputs(int nCardID);


        /// <summary>
        /// 读取指定卡的输入位状态
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">IO位</param>
        /// <returns></returns>
        bool ReadInputBit(int nCardID, int nBit);


        /// <summary>
        /// 读取指定卡的输入位状态
        /// </summary>
        /// <param name="strIoName">io名</param>
        /// <returns></returns>
        bool ReadInputBit(string strIoName);


        /// <summary>
        /// 读取卡所有输出信号
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <returns></returns>
        bool ReadAllOutputs(int nCardID);

        /// <summary>
        /// 读取指定卡的输出位状态
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">IO位</param>
        /// <returns></returns>
        bool ReadOutputBit(int nCardID, int nBit);

        /// <summary>
        /// 设置单个输出点
        /// </summary>
        /// <param name="nCardID">卡索引</param>
        /// <param name="nBit">IO位</param>
        /// <param name="bValue">写入值</param>
        /// <returns></returns>
        bool WriteOutputBit(int nCardID, int nBit, bool bValue);

        /// <summary>
        /// 设置单个输出点
        /// </summary>
        /// <param name="strIoName">IO名</param>
        /// <param name="bValue">写入值</param>
        /// <returns></returns>
        bool WriteOutputBit(string strIoName, bool bValue);


    }
}
