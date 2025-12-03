using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.MotionIo.Io
{
    /// <summary>
    /// IO卡接口
    /// </summary>
    public interface IIoControl
    {
        /// <summary>
        /// 卡号
        /// </summary>
        int CardNo { get; }

        /// <summary>
        /// 卡名称
        /// </summary>
        string CardName { get; }

        /// <summary>
        /// 是否连接
        /// </summary>
        bool IsConnected { get; }

        /// <summary>
        /// 读取指定输入点的状态
        /// </summary>
        /// <param name="bitIndex">位索引</param>
        /// <returns>状态值</returns>
        int ReadInputBit(int bitIndex);

        /// <summary>
        /// 读取指定输出点的状态
        /// </summary>
        /// <param name="bitIndex">位索引</param>
        /// <returns>状态值</returns>
        int ReadOutputBit(int bitIndex);

        /// <summary>
        /// 读取卡所有输入信号
        /// </summary>
        /// <param name="cardId">卡ID</param>
        /// <returns>输入信号值</returns>
        int ReadAllInputs(int cardId);

        /// <summary>
        /// 读取卡所有输出信号
        /// </summary>
        /// <param name="cardId">卡ID</param>
        /// <returns>输出信号值</returns>
        int ReadAllOutputs(int cardId);

        /// <summary>
        /// 设置单个输出点
        /// </summary>
        /// <param name="bitIndex">位索引</param>
        /// <param name="value">值</param>
        /// <returns>是否成功</returns>
        bool WriteOutputBit(int bitIndex, int value);


    }
}
