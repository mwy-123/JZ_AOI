using ACS.SPiiPlusNET;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Manual.MotionIO
{
    public sealed class ACSCommunicationCore
    {
        #region 单例
        private ACSCommunicationCore()
        {
            Channel = new ACS.SPiiPlusNET.Api();
        }
        private static ACSCommunicationCore _commuCore = new ACSCommunicationCore();

        public static ACSCommunicationCore GetHandler()
        {
            return _commuCore;
        }
        #endregion

        public string CoreID { get; set; }

        public string IPAddress { get; set; }

        public ACS.SPiiPlusNET.Api Channel { get; private set; }

        public bool IsConnected
        {
            get { return Channel.IsConnected; }
        }
        static bool IsPoiToPoi = true;
        /// <summary>
        /// 使用IP连接
        /// </summary>
        /// <param name="strIp"></param>
        /// <param name="IsPoiToPoi"></param>
        /// <returns></returns>
        public bool Connect(string strIp)
        {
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
