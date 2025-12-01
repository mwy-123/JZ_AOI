using JZNB.AOI.Camera.Abstractions;
using JZNB.AOI.Camera.Events;
using JZNB.AOI.Camera.Models;
using JZNB.AOI.Camera.Parameters;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Camera.Cameras.FrameGrabber
{
    /// <summary>
    /// Bopixel 采集卡相机
    /// </summary>
    public class BopixelCamera : ICamera
    {
        #region 私有字段
        /// <summary>
        /// Bopixel具体SDK实现
        /// </summary>
        private readonly BopixelAdapter _adapter;

        /// <summary>
        /// 相机配置
        /// </summary>
        private BopixelCameraConfig _config;

        /// <summary>
        /// 相机状态
        /// </summary>
        private CameraStatus _status = CameraStatus.Disconnected;
        /// <summary>
        /// 是否已释放
        /// </summary>
        private bool _disposed;
        private readonly object _lockObject = new();

        #endregion

        #region 属性
        /// <summary>
        /// 相机配置
        /// </summary>
        public ICameraConfig Config
        {
            get => _config;
            set => _config = (BopixelCameraConfig)value;
        }

        /// <summary>
        /// Bopixel具体SDK实现
        /// </summary>
        public ICameraAdapter Adapter
        {
            get => _adapter;
            set { }
        }

        /// <summary>
        /// 相机状态
        /// </summary>
        public CameraStatus Status
        {
            get => _status;
            set
            {
                if (_status != value)
                {
                    var oldStatus = _status;
                    _status = value;
                    OnStatusChanged(oldStatus, value);
                }
            }
        }


        /// <summary>
        /// 是否已连接相机
        /// </summary>
        public bool IsConnected
        {
            get => _adapter.IsOpen;
            set { }
        }

        /// <summary>
        /// 是否已开始采集
        /// </summary>
        public bool IsGrabbing
        {
            get => _adapter.IsCapturing;
            set { }
        }

        /// <summary>
        /// 相机唯一标识
        /// </summary>
        public string Id => $"Bopixel_Card{_config.CardIndex}_Cam{_config.CameraIndex}";

        /// <summary>
        /// 采集卡索引
        /// </summary>
        public uint CardIndex => _config.CardIndex;

        /// <summary>
        /// 相机索引
        /// </summary>
        public uint CameraIndex => _config.CameraIndex;

        /// <summary>
        /// Bopixel专用配置
        /// </summary>
        public BopixelCameraConfig BopixelConfig => _config;

        #endregion

        #region 事件
        /// <summary>
        /// 采集到新帧事件
        /// </summary>
        public event EventHandler<FrameData>? FrameArrived;

        /// <summary>
        /// 相机状态变更事件
        /// </summary>
        public event EventHandler<CameraStatus>? StatusChanged;

        /// <summary>
        /// 错误事件
        /// </summary>
        public event EventHandler<CameraErrorEvents>? ErrorOccurred;

        #endregion

        #region 构造函数

        /// <summary>
        /// 创建 Bopixel 相机实例
        /// </summary>
        public BopixelCamera(BopixelAdapter adapter, BopixelCameraConfig config)
        {
            _adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

        /// <summary>
        /// 创建 Bopixel 相机实例
        /// </summary>
        /// <param name="cardIndex">采集卡索引</param>
        /// <param name="cameraIndex">相机索引</param>
        /// <param name="name">相机名称</param>
        public BopixelCamera(uint cardIndex, uint cameraIndex, string? name = null)
        {
            _adapter = new BopixelAdapter(cardIndex, cameraIndex);
            _config = new BopixelCameraConfig
            {
                CardIndex = cardIndex,
                CameraIndex = cameraIndex,
                Name = name ?? $"Bopixel_Card{cardIndex}_Cam{cameraIndex}",
                ConnectionType = ConnectionType.FrameGrabber
            };
        }

        #endregion

        #region 连接控制
        /// <summary>
        /// 连接相机
        /// </summary>
        /// <returns>是否连接成功</returns>
        public bool Connect()
        {
            lock (_lockObject)
            {
                if (IsConnected) return true;

                try
                {
                    Status = CameraStatus.Connecting;

                    if (!_adapter.Open())
                    {
                        OnError(-1, $"打开设备失败: {_adapter.GetLastError()}");
                        Status = CameraStatus.Error;
                        return false;
                    }

                    // 连接成功后读取相机信息
                    RefreshCameraInfo();

                    Status = CameraStatus.Connected;
                    LogService.Instance.Info($"[{Id}] 连接成功", "Bopixel");
                    return true;
                }
                catch (Exception ex)
                {
                    OnError(-1, $"连接异常: {ex.Message}");
                    Status = CameraStatus.Error;
                    return false;
                }
            }
        }

        /// <summary>
        /// 断开相机连接
        /// </summary>
        /// <returns>是否断开成功</returns>
        public bool Disconnect()
        {
            lock (_lockObject)
            {
                if (!IsConnected) return true;

                try
                {
                    if (IsGrabbing)
                    {
                        StopGrabbing();
                    }

                    if (!_adapter.Close())
                    {
                        OnError(-1, $"关闭设备失败: {_adapter.GetLastError()}");
                        return false;
                    }

                    Status = CameraStatus.Disconnected;
                    LogService.Instance.Info($"[{Id}] 已断开连接", "Bopixel");
                    return true;
                }
                catch (Exception ex)
                {
                    OnError(-1, $"断开连接异常: {ex.Message}");
                    return false;
                }
            }
        }

        /// <summary>
        /// 刷新相机信息到配置
        /// </summary>
        private void RefreshCameraInfo()
        {
            if (_adapter.GetCameraInfo(out var camInfo))
            {
                _config.VendorName = camInfo.device_vendor_name ?? "";
                _config.ModelName = camInfo.device_model_name ?? "";
                _config.SerialNumber = camInfo.device_serial_number ?? "";
                _config.Width = camInfo.width;
                _config.Height = camInfo.height;
                _config.OffsetX = camInfo.offset_x;
                _config.OffsetY = camInfo.offset_y;
            }

            // 读取曝光和增益
            if (_adapter.GetFloat("ExposureTime", out double exposure))
                _config.ExposureTime = exposure;

            if (_adapter.GetFloat("Gain", out double gain))
                _config.Gain = gain;
        }

        #endregion

        #region 采集控制
        /// <summary>
        /// 开始采集（默认 32 个缓冲区）
        /// </summary>
        /// <returns>是否开始采集成功</returns>
        public bool StartGrabbing() => StartGrabbing(32);

        /// <summary>
        /// 开始采集
        /// </summary>
        /// <param name="bufferCount">缓冲区数量</param>
        /// <returns>是否开始采集成功</returns>
        public bool StartGrabbing(uint bufferCount)
        {
            lock (_lockObject)
            {
                if (!IsConnected)
                {
                    OnError(-1, "相机未连接");
                    return false;
                }

                if (IsGrabbing) return true;

                try
                {
                    if (!_adapter.StartCapture(bufferCount, OnFrameArrived))
                    {
                        OnError(-1, $"启动采集失败: {_adapter.GetLastError()}");
                        return false;
                    }

                    Status = CameraStatus.Grabbing;
                    return true;
                }
                catch (Exception ex)
                {
                    OnError(-1, $"启动采集异常: {ex.Message}");
                    return false;
                }
            }
        }

        /// <summary>
        /// 停止采集
        /// </summary>
        /// <returns>是否停止采集成功</returns>
        public bool StopGrabbing()
        {
            lock (_lockObject)
            {
                if (!IsGrabbing) return true;

                try
                {
                    if (!_adapter.StopCapture())
                    {
                        OnError(-1, $"停止采集失败: {_adapter.GetLastError()}");
                        return false;
                    }

                    Status = CameraStatus.Connected;
                    return true;
                }
                catch (Exception ex)
                {
                    OnError(-1, $"停止采集异常: {ex.Message}");
                    return false;
                }
            }
        }

        /// <summary>
        /// 触发一次采集
        /// </summary>
        /// <returns>是否触发成功</returns>
        public bool TriggerOnce()
        {
            if (!IsGrabbing)
            {
                OnError(-1, "相机未在采集中，无法触发");
                return false;
            }

            return _adapter.SoftwareTrigger();
        }

        #endregion

        #region 参数设置 - 曝光与增益

        /// <summary>
        /// 设置曝光时间（微秒）
        /// </summary>
        public bool SetExposureTime(double exposureUs)
        {
            if (!IsConnected) return false;

            if (_adapter.SetFloat("ExposureTime", exposureUs, ParameterLevel.Camera))
            {
                _config.ExposureTime = exposureUs;
                return true;
            }
            return false;
        }

        /// <summary>
        /// 获取曝光时间
        /// </summary>
        public double GetExposureTime()
        {
            if (!IsConnected) return _config.ExposureTime;

            if (_adapter.GetFloat("ExposureTime", out double value))
            {
                _config.ExposureTime = value;
            }
            return _config.ExposureTime;
        }

        /// <summary>
        /// 设置增益
        /// </summary>
        public bool SetGain(double gain)
        {
            if (!IsConnected) return false;

            // 设置增益选择器
            _adapter.SetString("GainSelector", "AnalogAll", ParameterLevel.Camera);

            if (_adapter.SetFloat("Gain", gain, ParameterLevel.Camera))
            {
                _config.Gain = gain;
                return true;
            }
            return false;
        }

        /// <summary>
        /// 获取增益
        /// </summary>
        public double GetGain()
        {
            if (!IsConnected) return _config.Gain;

            _adapter.SetString("GainSelector", "AnalogAll", ParameterLevel.Camera);
            if (_adapter.GetFloat("Gain", out double value))
            {
                _config.Gain = value;
            }
            return _config.Gain;
        }

        #endregion

        #region 参数设置 - ROI

        /// <summary>
        /// 设置ROI
        /// </summary>
        public bool SetRoi(long width, long height, long offsetX = 0, long offsetY = 0)
        {
            if (!IsConnected) return false;

            bool success = true;
            success &= _adapter.SetInteger("OffsetX", offsetX, ParameterLevel.Camera);
            success &= _adapter.SetInteger("OffsetY", offsetY, ParameterLevel.Camera);
            success &= _adapter.SetInteger("Width", width, ParameterLevel.Camera);
            success &= _adapter.SetInteger("Height", height, ParameterLevel.Camera);

            if (success)
            {
                _config.Width = width;
                _config.Height = height;
                _config.OffsetX = offsetX;
                _config.OffsetY = offsetY;
            }

            return success;
        }

        /// <summary>
        /// 获取当前ROI
        /// </summary>
        public (long Width, long Height, long OffsetX, long OffsetY) GetRoi()
        {
            if (IsConnected)
            {
                if (_adapter.GetInteger("Width", out long w)) _config.Width = w;
                if (_adapter.GetInteger("Height", out long h)) _config.Height = h;
                if (_adapter.GetInteger("OffsetX", out long ox)) _config.OffsetX = ox;
                if (_adapter.GetInteger("OffsetY", out long oy)) _config.OffsetY = oy;
            }

            return (_config.Width, _config.Height, _config.OffsetX, _config.OffsetY);
        }

        #endregion

        #region 触发模式配置

        /// <summary>
        /// 配置为自由运行模式（FreeRun）
        /// </summary>
        public bool ConfigureFreeRunMode()
        {
            if (!IsConnected) return false;

            bool success = true;

            // 关闭触发模式
            success &= _adapter.SetString("TriggerMode", "Off", ParameterLevel.Camera);
            // 设置自曝光模式
            success &= _adapter.SetString("ExposureMode", "Timed", ParameterLevel.Camera);

            if (success)
            {
                _config.TriggerMode = TriggerMode.Off;
                _config.TriggerSource = TriggerSource.Software;
                LogService.Instance.Info($"[{Id}] 已配置为自由运行模式", "Bopixel");
            }

            return success;
        }

        /// <summary>
        /// 配置为软触发模式（单次触发）
        /// </summary>
        public bool ConfigureSoftwareTriggerMode(
            double framePeriodUs = 10000,
            double exposurePulseUs = 1000,
            long pulseNumber = 1)
        {
            if (!IsConnected) return false;

            bool success = true;

            // 相机层配置
            success &= _adapter.SetString("TriggerMode", "On", ParameterLevel.Camera);

            // 尝试设置触发源
            if (!_adapter.SetString("TriggerSource", "LinkTrigger0", ParameterLevel.Camera))
            {
                success &= _adapter.SetString("TriggerSource", "CXPin", ParameterLevel.Camera);
            }

            // 设置自曝光模式
            _adapter.SetString("ExposureMode", "Timed", ParameterLevel.Camera);

            // 设备层配置
            success &= _adapter.SetString("DeviceTriggerMode", "Software", ParameterLevel.Device);
            success &= _adapter.SetFloat("DeviceFramePeriod", framePeriodUs, ParameterLevel.Device);
            success &= _adapter.SetFloat("DeviceExposureTime", exposurePulseUs, ParameterLevel.Device);
            success &= _adapter.SetInteger("DevicePulseNumber", pulseNumber, ParameterLevel.Device);

            if (success)
            {
                _config.TriggerMode = TriggerMode.On;
                _config.TriggerSource = TriggerSource.Software;
                _config.DeviceFramePeriod = framePeriodUs;
                _config.DeviceExposureTime = exposurePulseUs;
                _config.DevicePulseNumber = pulseNumber;
                LogService.Instance.Info($"[{Id}] 已配置为软触发模式 (周期={framePeriodUs}us, 脉宽={exposurePulseUs}us, 脉冲数={pulseNumber})", "Bopixel");
            }

            return success;
        }

        /// <summary>
        /// 配置为软触发连续模式（连续触发）
        /// </summary>
        public bool ConfigureContinuousSoftwareTriggerMode(
            double framePeriodUs = 10000,
            double exposurePulseUs = 1000)
        {
            return ConfigureSoftwareTriggerMode(framePeriodUs, exposurePulseUs, 0); // pulseNumber=0 表示连续
        }

        /// <summary>
        /// 配置为硬触发模式
        /// </summary>
        public bool ConfigureHardwareTriggerMode(
            string inputPort = "IIN11",
            double framePeriodUs = 10000,
            double exposurePulseUs = 1000,
            long pulseNumber = 1,
            double glitchFilterUs = 1.0)
        {
            if (!IsConnected) return false;

            bool success = true;

            // 相机层配置
            success &= _adapter.SetString("TriggerMode", "On", ParameterLevel.Camera);

            if (!_adapter.SetString("TriggerSource", "LinkTrigger0", ParameterLevel.Camera))
            {
                success &= _adapter.SetString("TriggerSource", "CXPin", ParameterLevel.Camera);
            }

            // 设备层配置 - 硬触发
            success &= _adapter.SetString("DeviceTriggerMode", "Hardware", ParameterLevel.Device);
            success &= _adapter.SetString("CardioInMask", inputPort, ParameterLevel.Device);
            success &= _adapter.SetFloat("CardioGlitchTime", glitchFilterUs, ParameterLevel.Device);
            success &= _adapter.SetFloat("DeviceFramePeriod", framePeriodUs, ParameterLevel.Device);
            success &= _adapter.SetFloat("DeviceExposureTime", exposurePulseUs, ParameterLevel.Device);
            success &= _adapter.SetInteger("DevicePulseNumber", pulseNumber, ParameterLevel.Device);

            if (success)
            {
                _config.TriggerMode = TriggerMode.On;
                _config.TriggerSource = TriggerSource.Hardware;
                _config.HardwareTriggerInput = inputPort;
                _config.DeviceFramePeriod = framePeriodUs;
                _config.DeviceExposureTime = exposurePulseUs;
                _config.DevicePulseNumber = pulseNumber;
                _config.GlitchFilterTime = glitchFilterUs;
                LogService.Instance.Info($"[{Id}] 已配置为硬触发模式 (端口={inputPort}, 脉冲数={pulseNumber})", "Bopixel");
            }

            return success;
        }

        /// <summary>
        /// 配置触发激活边沿
        /// </summary>
        public bool SetTriggerActivation(TriggerActivation activation)
        {
            if (!IsConnected) return false;

            string activationStr = activation switch
            {
                TriggerActivation.RisingEdge => "RisingEdge",
                TriggerActivation.FallingEdge => "FallingEdge",
                TriggerActivation.AnyEdge => "AnyEdge",
                TriggerActivation.LevelHigh => "LevelHigh",
                TriggerActivation.LevelLow => "LevelLow",
                _ => "RisingEdge"
            };

            if (_adapter.SetString("TriggerActivation", activationStr, ParameterLevel.Camera))
            {
                _config.TriggerActivation = activation;
                return true;
            }
            return false;
        }

        #endregion

        #region 图像处理配置

        /// <summary>
        /// 启用Bayer到RGB转换
        /// </summary>
        public bool EnableBayerToRgb(string outputFormat = "BGR")
        {
            if (!IsConnected) return false;

            bool success = _adapter.SetString("IspBayerEnable", "true", ParameterLevel.Device);
            if (success)
            {
                success = _adapter.SetString("IspOutputFormat", outputFormat, ParameterLevel.Device);
            }

            if (success)
            {
                LogService.Instance.Info($"[{Id}] Bayer转换已启用 (输出格式={outputFormat})", "Bopixel");
            }

            return success;
        }

        /// <summary>
        /// 禁用Bayer到RGB转换
        /// </summary>
        public bool DisableBayerToRgb()
        {
            if (!IsConnected) return false;
            return _adapter.SetString("IspBayerEnable", "false", ParameterLevel.Device);
        }

        #endregion

        #region 配置文件加载

        /// <summary>
        /// 从配置文件加载相机参数
        /// </summary>
        public bool LoadCameraConfigFile(string filePath)
        {
            if (!IsConnected) return false;
            return _adapter.LoadParametersFromFile(filePath, ParameterLevel.Camera);
        }

        /// <summary>
        /// 从配置文件加载设备参数
        /// </summary>
        public bool LoadDeviceConfigFile(string filePath)
        {
            if (!IsConnected) return false;
            return _adapter.LoadParametersFromFile(filePath, ParameterLevel.Device);
        }

        /// <summary>
        /// 从配置文件加载接口参数
        /// </summary>
        public bool LoadInterfaceConfigFile(string filePath)
        {
            if (!IsConnected) return false;
            return _adapter.LoadParametersFromFile(filePath, ParameterLevel.Interface);
        }

        #endregion

        #region 高级参数访问

        /// <summary>
        /// 设置整型参数
        /// </summary>
        public bool SetParameter(string feature, long value, ParameterLevel level = ParameterLevel.Camera)
        {
            return _adapter.SetInteger(feature, value, level);
        }

        /// <summary>
        /// 获取整型参数
        /// </summary>
        public bool GetParameter(string feature, out long value, ParameterLevel level = ParameterLevel.Camera)
        {
            return _adapter.GetInteger(feature, out value, level);
        }

        /// <summary>
        /// 设置浮点参数
        /// </summary>
        public bool SetParameter(string feature, double value, ParameterLevel level = ParameterLevel.Camera)
        {
            return _adapter.SetFloat(feature, value, level);
        }

        /// <summary>
        /// 获取浮点参数
        /// </summary>
        public bool GetParameter(string feature, out double value, ParameterLevel level = ParameterLevel.Camera)
        {
            return _adapter.GetFloat(feature, out value, level);
        }

        /// <summary>
        /// 设置字符串参数
        /// </summary>
        public bool SetParameter(string feature, string value, ParameterLevel level = ParameterLevel.Camera)
        {
            return _adapter.SetString(feature, value, level);
        }

        /// <summary>
        /// 获取字符串参数
        /// </summary>
        public bool GetParameter(string feature, out string value, ParameterLevel level = ParameterLevel.Camera)
        {
            return _adapter.GetString(feature, out value, level);
        }

        /// <summary>
        /// 执行命令
        /// </summary>
        public bool ExecuteCommand(string command, ParameterLevel level = ParameterLevel.Device)
        {
            return _adapter.ExecuteCommand(command, level);
        }

        #endregion

        #region 信息获取

        /// <summary>
        /// 获取相机详细信息
        /// </summary>
        public bool GetCameraDetails(out Bopixel.cxp_std_features details)
        {
            return _adapter.GetCameraInfo(out details);
        }

        /// <summary>
        /// 获取数据流信息
        /// </summary>
        public bool GetStreamInfo(out Bopixel.cxp_ds_info streamInfo)
        {
            return _adapter.GetDataStreamInfo(out streamInfo);
        }

        #endregion

        #region 事件处理

        private void OnFrameArrived(FrameData frame)
        {
            frame.CameraId = Id;
            FrameArrived?.Invoke(this, frame);
        }

        private void OnStatusChanged(CameraStatus oldStatus, CameraStatus newStatus)
        {
            StatusChanged?.Invoke(this, newStatus);
        }

        private void OnError(int errorCode, string errorMessage)
        {
            LogService.Instance.Error($"[{Id}] {errorMessage}", "Bopixel");
            ErrorOccurred?.Invoke(this, new CameraErrorEvents(Id, errorCode, errorMessage));
        }

        #endregion

        #region Dispose

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                Disconnect();
                _adapter.Dispose();
            }

            _disposed = true;
        }

        ~BopixelCamera()
        {
            Dispose(false);
        }

        #endregion
    }
}
