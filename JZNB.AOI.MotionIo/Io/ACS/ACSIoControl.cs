using ACS.SPiiPlusNET;
using JZNB.AOI.MotionIo.Communication;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.MotionIo.Io.ACS
{
    public class ACSIoControl : IIoControl
    {
        private int _cardNo;
        private string _cardName;

        /// <summary>
        /// 卡号
        /// </summary>
        public int CardNo => _cardNo;

        /// <summary>
        /// 卡名称
        /// </summary>
        public string CardName => _cardName;

        /// <summary>
        /// 是否连接
        /// </summary>
        public bool IsConnected => ACSCommunicationCore.Instance?.IsConnected ?? false;

        bool IsPoiToPoi = true;

        private Api Channel => ACSCommunicationCore.Instance.Channel;


        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="cardNo">卡号</param>
        /// <param name="cardName">卡名称</param>
        public ACSIoControl(int cardNo, string cardName = null)
        {
            _cardNo = cardNo;
            _cardName = cardName ?? $"ACS_IO_Card_{cardNo}";
        }

        /// <summary>
        /// 读取指定输入点的状态
        /// </summary>
        public int ReadInputBit(int bitIndex)
        {
            if (!IsConnected) return 0;

            try
            {
                string variableName = $"I{bitIndex}";
                object result = Channel.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (result is int intValue)
                {
                    return intValue >> bitIndex & 0x01;
                }
                return -1;
            }
            catch
            {
                return -1;
            }
        }

        /// <summary>
        /// 读取指定输出点的状态
        /// </summary>
        public int ReadOutputBit(int bitIndex)
        {
            if (!IsConnected) return 0;

            try
            {
                string variableName = $"V{bitIndex}";
                object result = Channel.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (result is double doubleValue)
                {
                    int intValue = Convert.ToInt32(doubleValue);
                    return intValue >> bitIndex & 0x01;
                }
                return -1;
            }
            catch
            {
                return -1;
            }
        }

        /// <summary>
        /// 读取卡所有输入信号
        /// </summary>
        public int ReadAllInputs(int cardId)
        {
            if (!IsConnected) return 0;

            try
            {
                string variableName = $"I{cardId}";
                object result = Channel.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (result is int intValue)
                {
                    return intValue;
                }
                return -1;
            }
            catch
            {
                return -1;
            }
        }

        /// <summary>
        /// 读取卡所有输出信号
        /// </summary>
        public int ReadAllOutputs(int cardId)
        {
            if (!IsConnected) return 0;

            try
            {
                string variableName = $"V{cardId}";
                object result = Channel.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (result is double doubleValue)
                {
                    return (int)doubleValue;
                }
                return -1;
            }
            catch
            {
                return -1;
            }
        }

        /// <summary>
        /// 设置单个输出点
        /// </summary>
        public bool WriteOutputBit(int bitIndex, int value)
        {
            if (!IsConnected) return false;

            try
            {
                // 直接设置输出
                Channel.SetOutput(_cardNo, bitIndex, value);

                // 读取当前输出值并更新
                string variableName = $"V{_cardNo}";
                object currentValue = Channel.ReadVariable(variableName, ProgramBuffer.ACSC_NONE);

                if (currentValue is double currentDouble)
                {
                    int currentInt = (int)currentDouble;
                    int mask = 1 << bitIndex;

                    int newValue = value != 0
                        ? currentInt | mask
                        : currentInt & ~mask;

                    Channel.WriteVariable((double)newValue, variableName, ProgramBuffer.ACSC_NONE);
                    return true;
                }

                return false;
            }
            catch
            {
                return false;
            }
        }
    }
}
