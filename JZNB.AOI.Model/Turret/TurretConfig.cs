using JZNB.AOI.Common;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.Turret
{
    /// <summary>
    /// 转塔配置
    /// </summary>
    public class TurretConfig
    {
        #region 基本信息

        /// <summary>
        /// 转塔ID（数据库主键）
        /// </summary>
        [SugarColumn(IsIdentity = true, IsPrimaryKey = true)]
        public int TurretId { get; set; }

        /// <summary>
        /// 转塔绑定在哪个相机
        /// </summary>
        private CameraType cameraType = CameraType.RedLightCamera;
        public CameraType CameraType
        {
            get { return cameraType; }
            set { cameraType = value; }
        }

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
        /// 转塔名称
        /// </summary>
        private string name = "";
        public string Name
        {
            get { return name; }
            set { name = value; }
        }

        /// <summary>
        /// 转塔品牌（用于工厂创建实例）
        /// </summary>
        private ETurretBrand turretBrand = ETurretBrand.MFOPT;
        public ETurretBrand TurretBrand
        {
            get { return turretBrand; }
            set { turretBrand = value; }
        }

        /// <summary>
        /// 转塔内部ID（用于内部调用）
        /// </summary>
        private ETurretID turretID = ETurretID.Turret;
        public ETurretID TurretID
        {
            get { return turretID; }
            set { turretID = value; }
        }

        /// <summary>
        /// 镜头孔位数量
        /// </summary>
        private int lensCount = 2;
        public int LensCount
        {
            get { return lensCount; }
            set { lensCount = value; }
        }

        #endregion

        #region 当前状态

        /// <summary>
        /// 当前选中的镜头位置索引 (1-based)
        /// </summary>
        private int currentLensIndex = 1;
        public int CurrentLensIndex
        {
            get { return currentLensIndex; }
            set { currentLensIndex = value; }
        }

        /// <summary>
        /// 转塔是否已连接（运行时状态）
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public bool IsConnected { get; set; } = false;

        /// <summary>
        /// 转塔是否正在动作（运行时状态）
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public bool IsRunning { get; set; } = false;

        /// <summary>
        /// 转塔是否已到位（运行时状态）
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public bool IsInPosition { get; set; } = false;

        /// <summary>
        /// 最后一次错误信息
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public string LastError { get; set; } = "";

        #endregion

        #region 通讯配置

        /// <summary>
        /// 通讯方式
        /// </summary>
        private Protocol protocol = Protocol.SerialPort;
        public Protocol Protocol
        {
            get { return protocol; }
            set { protocol = value; }
        }

        #region TCP通讯参数

        /// <summary>
        /// TCP IP地址
        /// </summary>
        private string tcpIpAddress = "192.168.0.100";
        public string TcpIpAddress
        {
            get { return tcpIpAddress; }
            set { tcpIpAddress = value; }
        }

        /// <summary>
        /// TCP 端口
        /// </summary>
        private int tcpPort = 5000;
        public int TcpPort
        {
            get { return tcpPort; }
            set { tcpPort = value; }
        }

        #endregion

        #region 串口通讯参数

        /// <summary>
        /// 串口号 (如: 3 表示 COM3)
        /// </summary>
        private int serialPort = 3;
        public int SerialPort
        {
            get { return serialPort; }
            set { serialPort = value; }
        }

        /// <summary>
        /// 串口波特率
        /// </summary>
        private int serialPortBaudRate = 9600;
        public int SerialPortBaudRate
        {
            get { return serialPortBaudRate; }
            set { serialPortBaudRate = value; }
        }

        /// <summary>
        /// 数据位长度
        /// </summary>
        private int serialPortDataBits = 8;
        public int SerialPortDataBits
        {
            get { return serialPortDataBits; }
            set { serialPortDataBits = value; }
        }

        /// <summary>
        /// 奇偶校验
        /// </summary>
        private Parity serialPortParity = Parity.None;
        public Parity SerialPortParity
        {
            get { return serialPortParity; }
            set { serialPortParity = value; }
        }

        /// <summary>
        /// 停止位
        /// </summary>
        private StopBits serialPortStopBits = StopBits.One;
        public StopBits SerialPortStopBits
        {
            get { return serialPortStopBits; }
            set { serialPortStopBits = value; }
        }

        #endregion

        #endregion

        #region 运动参数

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
        /// 切换镜头超时时间 (ms)
        /// </summary>
        private int switchTimeout = 5000;
        public int SwitchTimeout
        {
            get { return switchTimeout; }
            set { switchTimeout = value; }
        }

        /// <summary>
        /// 切换镜头后的稳定等待时间 (ms)
        /// <para>等待机械振动停止</para>
        /// </summary>
        private int stabilizationDelay = 200;
        public int StabilizationDelay
        {
            get { return stabilizationDelay; }
            set { stabilizationDelay = value; }
        }

        #endregion

        #region 镜头列表（运行时从数据库加载）

        /// <summary>
        /// 镜头配置列表
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public List<LensConfig> LensList { get; set; } = new List<LensConfig>();

        /// <summary>
        /// 获取当前镜头配置
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public LensConfig CurrentLens =>
            LensList?.FirstOrDefault(l => l.LensId == CurrentLensIndex);

        /// <summary>
        /// 获取基准镜头
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public LensConfig ReferenceLens =>
            LensList?.FirstOrDefault(l => l.IsReference) ?? LensList?.FirstOrDefault();

        /// <summary>
        /// 根据位置索引获取镜头
        /// </summary>
        public LensConfig GetLensByPosition(int positionIndex)
        {
            return LensList?.FirstOrDefault(l => l.LensId == positionIndex);
        }

        /// <summary>
        /// 根据倍率获取镜头
        /// </summary>
        public LensConfig GetLensByMagnification(Magnification magnification)
        {
            return LensList?.FirstOrDefault(l =>l.Magnification == magnification);
        }

        /// <summary>
        /// 获取启用的镜头列表
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public List<LensConfig> EnabledLensList =>
            LensList?.Where(l => l.Enable).OrderBy(l => l.LensId).ToList()
            ?? new List<LensConfig>();

        /// <summary>
        /// 获取所有倍率列表
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public List<Magnification> AvailableMagnifications =>
                EnabledLensList?
                    .Select(l => l.Magnification) // 枚举转double（利用底层数值）
                    .Distinct() // 去重
                    .OrderBy(m => m) // 按数值升序
                    .ToList()
                ?? new List<Magnification>();

        /// <summary>
        /// 获取当前镜头的目标位置
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public long CurrentLensPos => CurrentLens?.Pos ?? 0;

        #endregion

        #region 便捷属性（获取当前镜头的参数）

        /// <summary>
        /// 当前像素当量X (mm/pixel)
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public double CurrentPixelSizeX => CurrentLens?.PixelSizeX ?? 0.001;

        /// <summary>
        /// 当前像素当量Y (mm/pixel)
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public double CurrentPixelSizeY => CurrentLens?.PixelSizeY ?? 0.001;

        /// <summary>
        /// 当前镜头偏移X (mm)
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public double CurrentOffsetX => CurrentLens?.OffsetX ?? 0.0;

        /// <summary>
        /// 当前镜头偏移Y (mm)
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public double CurrentOffsetY => CurrentLens?.OffsetY ?? 0.0;

        /// <summary>
        /// 当前镜头偏移Z (mm)
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public double CurrentOffsetZ => CurrentLens?.OffsetZ ?? 0.0;

        /// <summary>
        /// 当前镜头倍率
        /// </summary>
        [SugarColumn(IsIgnore = true)]
        public Magnification? CurrentMagnification => CurrentLens?.Magnification;

        #endregion

        #region 辅助方法

        /// <summary>
        /// 验证镜头位置是否有效
        /// </summary>
        public bool IsValidLensPosition(int positionIndex)
        {
            return positionIndex >= 1 && positionIndex <= LensCount;
        }

        /// <summary>
        /// 检查是否可以切换到指定镜头
        /// </summary>
        public bool CanSwitchToLens(int positionIndex)
        {
            if (!Enable) return false;
            if (!IsValidLensPosition(positionIndex)) return false;
            if (IsRunning) return false;

            var lens = GetLensByPosition(positionIndex);
            return lens?.Enable ?? false;
        }

        /// <summary>
        /// 获取切换到指定镜头的目标位置
        /// </summary>
        public long GetTargetPos(int positionIndex)
        {
            var lens = GetLensByPosition(positionIndex);
            return lens?.Pos ?? 0;
        }

        /// <summary>
        /// 克隆配置
        /// </summary>
        public TurretConfig Clone()
        {
            var clone = new TurretConfig
            {
                TurretId = TurretId,
                CameraType = CameraType,
                Enable = Enable,
                Name = Name,
                TurretBrand = TurretBrand,
                TurretID = TurretID,
                LensCount = LensCount,
                CurrentLensIndex = CurrentLensIndex,
                Protocol = Protocol,
                TcpIpAddress = TcpIpAddress,
                TcpPort = TcpPort,
                SerialPort = SerialPort,
                SerialPortBaudRate = SerialPortBaudRate,
                SerialPortDataBits = SerialPortDataBits,
                SerialPortParity = SerialPortParity,
                SerialPortStopBits = SerialPortStopBits,
                VelocitySet = VelocitySet,
                StartVelocity = StartVelocity,
                HomeVelocity = HomeVelocity,
                PulseLength = PulseLength,
                SwitchTimeout = SwitchTimeout,
                StabilizationDelay = StabilizationDelay,
            };

            // 克隆镜头列表
            clone.LensList = LensList?.Select(l => l.Clone()).ToList()
                             ?? new List<LensConfig>();

            return clone;
        }

        public override string ToString()
        {
            return $"{Name} - 当前:{CurrentLensIndex}号镜头({CurrentMagnification.ToString()})";
        }

        #endregion
    }
}
