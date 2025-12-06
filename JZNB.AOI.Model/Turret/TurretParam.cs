using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;

namespace JZNB.AOI.Model.Turret
{
    [Serializable]
    public class TurretParam
    {
        /// <summary>
        /// 是否启用转塔
        /// </summary>
        private bool enable = true;
        public bool Enable
        {
            get { return enable; }
            set { enable = value; }
        }

        /// <summary>
        /// 转塔ID(供内部调用)
        /// </summary>
        private ETurretID turretID = ETurretID.Turret;

        public ETurretID TurretID
        {
            get { return turretID; }
            set { turretID = value; }
        }

        /// <summary>
        /// 转塔厂商
        /// </summary>
        private ETurretBrand turretBrand = ETurretBrand.MFOPT;
        public ETurretBrand TurretBrand
        {
            get { return turretBrand; }
            set { turretBrand = value; }
        }
        /// <summary>
        /// 端口号
        /// </summary>
        private int portId = 4;
        public int PortId
        {
            get { return portId; }
            set { portId = value; }
        }
        /// <summary>
        /// 串行波特率
        /// </summary>
        private int baudRate = 115200;
        public int BaudRate
        {
            get { return baudRate; }
            set { baudRate = value; }
        }

        /// <summary>
        /// 每个字节的标准数据位长度
        /// </summary>
        private int dataBits = 8;
        public int DataBits
        {
            get { return dataBits; }
            set { dataBits = value; }
        }

        /// <summary>
        /// 奇偶校验检查协议
        /// </summary>
        private Parity parity = Parity.Even;
        public Parity _Parity
        {
            get { return parity; }
            set { parity = value; }
        }

        /// <summary>
        /// 指定停止上使用的比特数
        /// </summary>
        private StopBits stopBits = StopBits.One;
        public StopBits _StopBits
        {
            get { return stopBits; }
            set { stopBits = value; }
        }
        // <summary>
        /// 指定流控制
        /// </summary>
        private Handshake handshake = Handshake.None;
        public Handshake _Handshake
        {
            get { return handshake; }
            set { handshake = value; }
        }
        // <summary>
        /// 超时时间
        /// </summary>
        private int timeOut = 3000;
        public int TimeOut
        {
            get { return timeOut; }
            set { timeOut = value; }
        }
        // <summary>
        /// 通讯地址
        /// </summary>
        private byte deviceAddress = 1;
        public byte DeviceAddress
        {
            get { return deviceAddress; }
            set { deviceAddress = value; }
        }
        // <summary>
        /// 缓冲区大小
        /// </summary>
        private int bufferSize = 4096;
        public int BufferSize
        {
            get { return bufferSize; }
            set { bufferSize = value; }
        }
        // <summary>
        /// 命令分隔符
        /// </summary>
        private string lineFlag = "CRLF";
        public string LineFlag
        {
            get { return lineFlag; }
            set { lineFlag = value; }
        }


        /// <summary>
        /// 位置1
        /// </summary>
        private long pos1 = 0;
        public long Pos1
        {
            get { return pos1; }
            set { pos1 = value; }
        }
        /// <summary>
        /// 位置2
        /// </summary>
        private long pos2 = 0;
        public long Pos2
        {
            get { return pos2; }
            set { pos2 = value; }
        }


        /// <summary>
        /// 运行速度
        /// </summary>
        private double velocitySet = 600;
        public double VelocitySet
        {
            get { return velocitySet; }
            set { velocitySet = value; }
        }
        /// <summary>
        /// 启动速度
        /// </summary>
        private double startVelocity = 10;
        public double StartVelocity
        {
            get { return startVelocity; }
            set { startVelocity = value; }
        }

        /// <summary>
        /// 回零速度
        /// </summary>
        private double homeVelocity = 10;
        public double HomeVelocity
        {
            get { return homeVelocity; }
            set { homeVelocity = value; }
        }

        /// <summary>
        /// 脉冲步进长度
        /// </summary>
        private uint pulseLength = 384;
        public uint PulseLength
        {
            get { return pulseLength; }
            set { pulseLength = value; }
        }
        /// <summary>
        /// 供内部调用的转塔ID
        /// </summary>
        public enum ETurretID : int
        {
            Turret = 0,
            Turret1,
        }

        /// <summary>
        /// 供转塔工厂创建实例使用的转塔品牌
        /// </summary>
        public enum ETurretBrand : int
        {
            MFOPT = 0,
            Other
        }


    }
    [Serializable]
    public class TurretParamConfig
    {
        public List<TurretParam> TurretConfigList { get; set; } = new List<TurretParam>();

        public TurretParamConfig()
        {
            //TurretParam turret = new TurretParam();
            //TurretConfigList.Add(turret);
        }
    }
}
