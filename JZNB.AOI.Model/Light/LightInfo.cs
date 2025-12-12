using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Light
{
    public class LightInfo: ObservableObject
    {

        /// <summary>
        /// 数据库主键ID
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int LightID { get; set; }

        /// <summary>
        /// 是否启用光源控制器
        /// </summary>
        private bool enable = true;
        public bool Enable
        {
            get { return enable; }
            set { enable = value; }
        }

        /// <summary>
        /// 光源绑定在那个相机
        /// </summary>
        private CameraType cameraType = CameraType.RedLightCamera;

        public CameraType CameraType
        {
            get { return cameraType; }
            set { cameraType = value; }
        }

        /// <summary>
        /// 光源厂商
        /// </summary>
        private LightBrand lightBrand = LightBrand.RedLight;
        public LightBrand LightBrand
        {
            get { return lightBrand; }
            set { lightBrand = value; }
        }

        /// <summary>
        /// 通讯方式(当前采取TCP协议)
        /// </summary>
        private Protocol communicate = Protocol.TCP;
        public Protocol Communicate
        {
            get { return communicate; }
            set { communicate = value; }
        }


        #region 连接信息
        /// <summary>
        /// IP地址(Tcp通信)
        /// </summary>
        private string tcpIpAddress = "192.168.0.2";
        public string TcpIpAddress
        {
            get { return tcpIpAddress; }
            set { tcpIpAddress = value; }
        }

        /// <summary>
        /// 端口(Tcp通信)
        /// </summary>
        private int tcpPort = 40001;
        public int TcpPort
        {
            get { return tcpPort; }
            set { tcpPort = value; }
        }

        /// <summary>
        /// 串行波特率(串口通信)
        /// </summary>
        private int serialPort = 3;

        /// <summary>
        /// 最大亮度值
        /// </summary>
        public int MaxIntensity
        {
            get { return maxIntensity; }
            set { maxIntensity = value; }
        }
        private int maxIntensity = 255;

        /// <summary>
        /// 最小亮度值
        /// </summary>
        public int MinIntensity
        {
            get { return minIntensity; }
            set { minIntensity = value; }
        }
        private int minIntensity = 0;


        public int SerialPort
        {
            get { return serialPort; }
            set { serialPort = value; }
        }
        /// <summary>
        /// 控制器 通道
        /// </summary>
        private int channelNum = 1;
        public int ChannelNum
        {
            get { return channelNum; }
            set { channelNum = value; }
        }

        /// <summary>
        /// Modbus从站地址（设备地址）
        /// </summary>
        private byte slaveId = 1;
        public byte SlaveId
        {
            get { return slaveId; }
            set { slaveId = value; }
        }

        /// <summary>
        /// 串行波特率(串口通信)
        /// </summary>
        private int serialPortBaudRate = 4800;
        public int SerialPortBaudRate
        {
            get { return serialPortBaudRate; }
            set { serialPortBaudRate = value; }
        }

        /// <summary>
        /// 每个字节的标准数据位长度(串口通信)
        /// </summary>
        private int serialPortDataBits = 8;
        public int SerialPortDataBits
        {
            get { return serialPortDataBits; }
            set { serialPortDataBits = value; }
        }

        /// <summary>
        /// 奇偶校验检查协议（串口通信）
        /// </summary>
        private Parity serialPortParity = Parity.Even;
        public Parity SerialPortParity
        {
            get { return serialPortParity; }
            set { serialPortParity = value; }
        }

        /// <summary>
        /// 指定停止上使用的比特数（串口通信）
        /// </summary>
        private StopBits serialPortStopBits = StopBits.One;
        public StopBits SerialPortStopBits
        {
            get { return serialPortStopBits; }
            set { serialPortStopBits = value; }
        }
        #endregion
    }
}
