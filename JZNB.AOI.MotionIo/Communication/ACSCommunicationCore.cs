using ACS.SPiiPlusNET;
using JZNB.AOI.MotionIo.Motion;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.MotionIo.Communication
{
    /// <summary>
    /// ACS通讯类
    /// </summary>
    public sealed class ACSCommunicationCore
    {
        #region 单例
        private static readonly Lazy<ACSCommunicationCore> _instance =
           new(() => new ACSCommunicationCore(), LazyThreadSafetyMode.ExecutionAndPublication);

        public static ACSCommunicationCore Instance = _instance.Value;

        #endregion

        public string CoreID { get; set; }

        public string IPAddress { get; set; }

        public ACS.SPiiPlusNET.Api Channel { get; private set; }

        public bool IsConnected
        {
            get { return Channel.IsConnected; }
        }
        static bool IsPoiToPoi = true;

        private ACSCommunicationCore()
        {
            Channel = new Api();
        }
        /// <summary>
        /// 使用IP连接
        /// </summary>
        /// <param name="strIp"></param>
        /// <param name="IsPoiToPoi"></param>
        /// <returns></returns>
        public bool Connect(string strIp)
        {
            MotionMgr.Instance.Init();
            if (Channel.IsConnected) return true;
            //if (string.IsNullOrEmpty(strIp)) return false;
            int Protocol;
            if (IsPoiToPoi)             //  Point to Point
                Protocol = (int)EthernetCommOption.ACSC_SOCKET_DGRAM_PORT;
            else
                Protocol = (int)EthernetCommOption.ACSC_SOCKET_STREAM_PORT;

            //Channel.OpenCommEthernet(strIp, Protocol);
            Channel.OpenCommSimulator();
            return Channel.IsConnected;
        }

        public void Disconnect()
        {
            if (IsConnected)
            {
                Channel.CloseMessageBuffer();
                Channel.CloseComm();
            }
        }

    }
}
