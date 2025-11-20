using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO.Ports;
using System.Threading.Tasks;


namespace JZNB.AOI.Manual.Turret
{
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
        private TurretID turretID = TurretID.Turret;
       
        public TurretID TurretID
        {
            get { return turretID; }
            set { turretID = value; }
        }

        /// <summary>
        /// 转塔厂商
        /// </summary>
        private TurretBrand turretBrand = TurretBrand.Mitutoyo;
        public TurretBrand TurretBrand
        {
            get { return turretBrand; }
            set { turretBrand = value; }
        }

        /// <summary>
        /// 气缸控制IO
        /// </summary>
        public string CylinderControlIO
        {
            get;
            set;
        }
        /// <summary>
        /// 气缸伸出到位的IO
        /// </summary>
        public string CylinderExtendIO
        {
            get;
            set;
        }
        /// <summary>
        /// 气缸缩回到位的IO
        /// </summary>
        public string CylinderWithdrawIO
        {
            get;
            set;
        }

        /// <summary>
        /// 串行波特率
        /// </summary>
        private int baudRate = 4800;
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

        ///// <summary>
        ///// 奇偶校验检查协议
        ///// </summary>
        //private Parity parity = Parity.Even;
        //public Parity Parity
        //{
        //    get { return parity; }
        //    set { parity = value; }
        //}

        ///// <summary>
        ///// 指定停止上使用的比特数
        ///// </summary>
        //private StopBits stopBits = StopBits.One;
        //public StopBits StopBits
        //{
        //    get { return stopBits; }
        //    set { stopBits = value; }
        //}

        /// <summary>
        /// 串行通信中是否启用请求发送 (RTS) 信号
        /// </summary>
        private bool rtsEnable = true;
        public bool RtsEnable
        {
            get { return rtsEnable; }
            set { rtsEnable = value; }
        }


        /// <summary>
        /// 端口名
        /// </summary>
        private string portName = "COM4";
        public string PortName
        {
            get { return portName; }
            set { portName = value; }
        }

        private List<TurretLensInfo> listLensInfo = new List<TurretLensInfo>();
        /// <summary>
        /// 镜头列表
        /// </summary>
        public List<TurretLensInfo> ListLensInfo
        {
            get { return listLensInfo; }
            set { listLensInfo = value; }
        }
    }

    /// <summary>
    /// 供内部调用的转塔ID
    /// </summary>
    public enum TurretID : int
    {
        Turret = 0,
        Turret1,
    }

    /// <summary>
    /// 供转塔工厂创建实例使用的转塔品牌
    /// </summary>
    public enum TurretBrand : int
    {
        Mitutoyo = 0,
        ACSCylinder
    }
    /// <summary>
    /// 转塔上安装的镜头信息
    /// </summary>
    public class TurretLensInfo
    {
        private bool enable = true;
        /// <summary>
        /// 镜头使能
        /// </summary>
        public bool Enable
        {
            get { return enable; }
            set { enable = value; }
        }

        //private string multiplier = EnumLensId.Lens_5X;
        ///// <summary>
        ///// 暂时用不上，倍率，格式举例：5X，2.5X等
        ///// </summary>
        //public string Multiplier
        //{
        //    get { return multiplier; }
        //    set { multiplier = value; }
        //}


        private int lensIndex = 1;
        /// <summary>
        /// 镜头对应转塔的旋转位置编号
        /// </summary>
        public int LensIndex
        {
            get { return lensIndex; }
            set { lensIndex = value; }
        }

        private string lensID = EnumLensId.Lens_5X;
        /// <summary>
        /// 镜头标识，不可重复，具体取值定义在EnumLensId类里。
        /// </summary>
        public string LensID
        {
            get { return lensID; }
            set { lensID = value; }
        }
    }
    public static class EnumLensId
    {
        public static readonly string Lens_2X = "2X";
        public static readonly string Lens_2Dot5X = "2.5X";
        public static readonly string Lens_5X = "5X";
        public static readonly string Lens_7Dot5X = "7.5X";
        public static readonly string Lens_10X = "10X";
        public static readonly string Lens_20X = "20X";
    }
}
