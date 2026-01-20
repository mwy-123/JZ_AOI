using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Light;
using JZNB.AOI.Globals.Turret;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Navigation;

namespace JZNB.AOI.Globals.Camera.Bopixels
{
    /// <summary>
    /// Bopixel 采集卡相机
    /// </summary>
    public class BopixelCamera : ObservableObject,ICamera
    {
        #region 私有字段

        private readonly BopixelAdapter _adapter;
        private BopixelCameraConfig _config;
        private CameraStatus _status = CameraStatus.Disconnected;
        private bool _disposed;
        private readonly object _lockObject = new();

        /// <summary>
        /// 图像索引计数器
        /// </summary>
        private ulong _imageIndex = 0;

        /// <summary>
        /// 丢帧计数器
        /// </summary>
        private ulong _lostImageIndex = 0;


        /// <summary>
        /// 光源控制器（统一接口）
        /// </summary>
        public ILightControl? LightControl { get; set; }

        /// <summary>
        /// 光源是否支持触发模式
        /// </summary>
        public bool SupportsTriggerMode => LightControl is ITriggerModeLight;

        /// <summary>
        /// 光源获取触发模式（如果支持）
        /// </summary>
        public ITriggerModeLight? TriggerModeLight => LightControl as ITriggerModeLight;

        /// <summary>
        /// 转塔对象
        /// </summary>
        public MFTurret? MFTurret { get; set; }

        /// <summary>
        /// 软触发等待事件
        /// </summary>
        private readonly AutoResetEvent _grabWaitEvent = new(false);

        /// <summary>
        /// 软触发等待超时时间(毫秒)
        /// </summary>
        private int _waitTimeout = 3000;

        /// <summary>
        /// 当前帧（用于GrabOne）
        /// </summary>
        private FrameData? _currentFrame = null;

        private bool IsGetGrabOne { get; set; } = false;

        /// <summary>
        /// 是否停止采集标志
        /// </summary>
        private bool _isGrabStopped = true;

        /// <summary>
        /// 帧处理队列（异步处理，避免回调阻塞）
        /// </summary>
        private readonly BlockingCollection<FrameData> _frameQueue = new();

        /// <summary>
        /// 帧处理任务
        /// </summary>
        private Task? _frameProcessTask;

        /// <summary>
        /// 帧处理取消令牌
        /// </summary>
        private CancellationTokenSource? _frameProcessCts;

        #endregion

        #region 属性

        public ICameraConfig Config
        {
            get => _config;
            set => _config = (BopixelCameraConfig)value;
        }

        public ICameraAdapter Adapter
        {
            get => _adapter;
            set { }
        }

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

        public bool IsConnected
        {
            get => _adapter.IsOpen;
            set { }
        }



        public bool IsGrabbing
        {
            get => _adapter.IsCapturing;
        }

        public string Id => $"Bopixel_Card{_config.CardIndex}_Cam{_config.CameraIndex}";
        public uint CardIndex => _config.CardIndex;
        public uint CameraIndex => _config.CameraIndex;
        public BopixelCameraConfig BopixelConfig => _config;

        /// <summary>
        /// 获取触发计数
        /// </summary>
        public ulong TriggerCount => _imageIndex;

        /// <summary>
        /// 获取丢帧计数
        /// </summary>
        public ulong LostFrameCount => _lostImageIndex;

        #endregion

        #region 事件

        public event EventHandler<FrameData>? FrameArrived;
        public event EventHandler<CameraStatus>? StatusChanged;
        public event EventHandler<CameraErrorEvents>? ErrorOccurred;

        /// <summary>
        /// 带索引的帧到达事件（用于硬触发排序）
        /// </summary>
        public event EventHandler<KeyValuePair<DieLocaInfo, FrameData>>? IndexedFrameArrived;

        #endregion

        #region 构造函数

        public BopixelCamera(BopixelAdapter adapter, BopixelCameraConfig config)
        {
            _adapter = adapter ?? throw new ArgumentNullException(nameof(adapter));
            _config = config ?? throw new ArgumentNullException(nameof(config));
        }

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

        #region 光源便捷方法

        /// <summary>
        /// 设置光源亮度（统一接口）
        /// </summary>
        public bool SetLightIntensity(int intensity)
        {
            if (LightControl == null || !LightControl.IsConnected)
                return false;

            LightControl.SetIntensity(intensity);
            return true;
        }

        /// <summary>
        /// 开灯
        /// </summary>
        public bool TurnOnLight()
        {
            if (LightControl == null || !LightControl.IsConnected)
                return false;

            LightControl.TurnOn();
            return true;
        }

        /// <summary>
        /// 关灯
        /// </summary>
        public bool TurnOffLight()
        {
            if (LightControl == null || !LightControl.IsConnected)
                return false;

            LightControl.TurnOff();
            return true;
        }

        /// <summary>
        /// 设置触发模式（仅支持的光源有效）
        /// </summary>
        public bool SetLightTriggerMode(bool isNcMode)
        {
            if (TriggerModeLight == null)
            {
                LogService.Instance.Warn($"[{Id}] 当前光源不支持触发模式", "Bopixel");
                return false;
            }

            TriggerModeLight.SetTriggerMode(isNcMode);
            return true;
        }

        /// <summary>
        /// 根据光源类型执行特定操作
        /// </summary>
        public void ConfigureLightForGrabbing()
        {
            if (LightControl == null) return;

            // 通用设置 - 所有光源都支持
            LightControl.SetIntensity(LightControl.LightInfo.MaxIntensity / 2);
            LightControl.TurnOn();

            // 特定设置 - 只有支持触发模式的光源
            if (TriggerModeLight != null)
            {
                // 硬触发模式下使用触发模式
                if (_config.TriggerMode == TriggerMode.On)
                {
                    TriggerModeLight.SetTriggerMode(false); // 触发模式
                }
                else
                {
                    TriggerModeLight.SetTriggerMode(true);  // 常亮模式
                }
            }
        }

        #endregion

        #region 连接控制

        public bool Connect()
        {
                if (IsConnected) return true;

                try
                {
                    Status = CameraStatus.Connecting;

                    // 使用配置的固件模式和链路配置打开
                    if (!_adapter.Open(_config.FirmwareMode, _config.LinkConfiguration))
                    {
                        OnPropertyChanged(nameof(IsConnected));
                        OnError(-1, $"打开设备失败: {_adapter.GetLastError()}");
                        Status = CameraStatus.Error;
                        return false;
                    }
                    OnPropertyChanged(nameof(IsConnected));
                    RefreshCameraInfo();
                    Status = CameraStatus.Connected;
                    LogService.Instance.Info($"[{Id}] 连接成功", "Bopixel");
                    return true;
                }
                catch (Exception ex)
                {
                    OnPropertyChanged(nameof(IsConnected));
                    OnError(-1, $"连接异常: {ex.Message}");
                    Status = CameraStatus.Error;
                    return false;
                }
        }

        public bool Disconnect()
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
                        OnPropertyChanged(nameof(IsConnected));
                        OnError(-1, $"关闭设备失败: {_adapter.GetLastError()}");
                        return false;
                    }
                    OnPropertyChanged(nameof(IsConnected));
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
            if (_adapter.GetExposureTime(out double exposure))
                _config.ExposureTime = exposure;

            if (_adapter.GetFloat("Gain", out double gain))
                _config.Gain = gain;
        }

        #endregion

        #region 采集控制

        public bool StartGrabbing() => StartGrabbing(32);

        public bool StartGrabbing(uint bufferCount)
        {
                if (!IsConnected)
                {
                    OnError(-1, "相机未连接");
                    return false;
                }

                if (IsGrabbing) return true;

                try
                {
                    // 启动帧处理任务
                    StartFrameProcessing();

                    if (!_adapter.StartCapture(bufferCount, OnFrameArrived))
                    {
                        OnError(-1, $"启动采集失败: {_adapter.GetLastError()}");
                        StopFrameProcessing();
                        return false;
                    }

                    _isGrabStopped = false;
                    Status = CameraStatus.Grabbing;
                    return true;
                }
                catch (Exception ex)
                {
                    OnError(-1, $"启动采集异常: {ex.Message}");
                    StopFrameProcessing();
                    return false;
                }
        }

        public bool StopGrabbing()
        {
                if (!IsGrabbing) return true;

                try
                {
                    if (!_adapter.StopCapture())
                    {
                        OnError(-1, $"停止采集失败: {_adapter.GetLastError()}");
                        return false;
                    }

                    // 停止帧处理
                    StopFrameProcessing();

                    // 重置计数器
                    _isGrabStopped = true;
                    _imageIndex = 0;
                    _lostImageIndex = 0;
                    _grabWaitEvent.Reset();

                    Status = CameraStatus.Connected;
                    return true;
                }
                catch (Exception ex)
                {
                    OnError(-1, $"停止采集异常: {ex.Message}");
                    return false;
                }
        }


        /// <summary>
        /// 软触发一次
        /// </summary>
        /// <returns></returns>
        public bool TriggerOnce()
        {
            if (!IsGrabbing)
            {
                OnError(-1, "相机未在采集中，无法触发");
                return false;
            }

            return _adapter.SoftwareTrigger();
        }

        /// <summary>
        /// 软触发并等待获取一帧图像
        /// </summary>
        /// <param name="timeout">超时时间（毫秒），默认使用配置的超时时间</param>
        /// <returns>采集到的图像帧，超时返回null</returns>
        public FrameData? GrabOne(int timeout = -1)
        {
            if (!IsConnected)
            {
                OnError(-1, "相机未连接");
                return null;
            }

            // 如果正在连续采集，需要先停止
            if (IsGrabbing && !_isGrabStopped)
            {
                StopGrabbing();
            }
            IsGetGrabOne = true;
            ConfigureSoftwareTriggerMode(Config.DeviceFramePeriod, Config.ExposureTime);
            Config.TriggerSource = TriggerSource.Software;
            Config.TriggerMode = TriggerMode.On;


            // 启动采集
            if (!StartGrabbing(16))
            {
                return null;
            }

            _currentFrame = null;
            _grabWaitEvent.Reset();

            // 发送软触发
            TriggerOnce();



            // 等待图像返回
            int waitTime = timeout > 0 ? timeout : _waitTimeout;
            if (_grabWaitEvent.WaitOne(waitTime))
            {
                //StopGrabbing();
                IsGetGrabOne = false;
                return _currentFrame;
            }

            LogService.Instance.Warn($"[{Id}] GrabOne超时", "Bopixel");
            return null;
        }


        /// <summary>
        /// 开始IO采集
        /// </summary>
        /// <returns></returns>
        public bool StartIOGrab()
        {
            Config.CollectMode = CollectMode.Hardware;
            ConfigureCameraIoHardwareTriggerMode("Line1");
            Config.TriggerMode = TriggerMode.On;
            Config.TriggerSource = TriggerSource.Line1;
             StartGrabbing();
            return true;
        }


        #endregion

        #region 帧处理

        private void StartFrameProcessing()
        {
            _frameProcessCts = new CancellationTokenSource();
            _frameProcessTask = Task.Run(() => ProcessFrames(_frameProcessCts.Token));
        }

        private void StopFrameProcessing()
        {
            _frameProcessCts?.Cancel();
            try
            {
                _frameProcessTask?.Wait(1000);
            }
            catch { }
            _frameProcessCts?.Dispose();
            _frameProcessCts = null;
            _frameProcessTask = null;

            // 清空队列
            while (_frameQueue.TryTake(out _)) { }
        }

        private void ProcessFrames(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    if (_frameQueue.TryTake(out var frame, 100, token))
                    {
                        // 更新当前帧（用于GrabOne）
                        _currentFrame = frame;
                        _grabWaitEvent.Set();

                        //if (IsGetGrabOne)
                        //{
                        //    //_frameProcessCts?.Cancel();
                        //    continue;
                        //}

                        // 触发事件
                        FrameArrived?.Invoke(this, frame);
                        IndexedFrameArrived?.Invoke(this, new KeyValuePair<DieLocaInfo, FrameData>(frame.DieLocaInfo, frame));
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"[{Id}] 帧处理异常: {ex.Message}", "Bopixel");
                }
            }
        }


        private void OnFrameArrived(FrameData frame)
        {
            ulong index = Interlocked.Increment(ref _imageIndex);
            frame.CameraId = Id;

            // 放入队列异步处理
            if (!_frameQueue.TryAdd(frame))
            {
                Interlocked.Increment(ref _lostImageIndex);
                LogService.Instance.Warn($"[{Id}] 帧队列已满，丢弃帧 {index}", "Bopixel");
            }
        }

        #endregion

        #region 触发模式配置

        /// <summary>
        /// 配置为自由运行模式
        /// </summary>
        public bool ConfigureFreeRunMode()
        {
            if (!IsConnected) return false;

            try
            {
                bool success = true;
                double framePeriod = _config.DeviceFramePeriod > 0 ? _config.DeviceFramePeriod : 10000.0; // 10ms = 100FPS
                double exposurePeriod = _config.DeviceExposureTime > 0 ? _config.DeviceExposureTime : 1000.0;

                // 1. 设备层：配置为软触发模式
                success &= _adapter.SetString("DeviceTriggerMode", "Software", ParameterLevel.Device);
                success &= _adapter.SetFloat("DeviceFramePeriod", framePeriod, ParameterLevel.Device);
                success &= _adapter.SetFloat("DeviceExposureTime", exposurePeriod, ParameterLevel.Device);

                // 2. 相机层：设置自曝光模式
                success &= _adapter.SetString("ExposureMode", "Timed", ParameterLevel.Camera);
                if (success)
                {
                    _adapter.ExposureCxpMode = false; // 使用相机自曝光
                }

                // 3. 相机层：关闭触发模式
                success &= _adapter.SetString("TriggerMode", "Off", ParameterLevel.Camera);

                // 4. 相机层：设置触发源（兼容不同相机）
                if (!_adapter.SetString("TriggerSource", "LinkTrigger0", ParameterLevel.Camera))
                {
                    _adapter.SetString("TriggerSource", "CXPin", ParameterLevel.Camera);
                }

                if (success)
                {
                    _config.TriggerMode = TriggerMode.Off;
                    _config.TriggerSource = TriggerSource.Software;
                    LogService.Instance.Info($"[{Id}] 已配置为自由运行模式 (FramePeriod={framePeriod}us)", "Bopixel");
                }

                return success;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[{Id}] 配置FreeRun模式异常: {ex.Message}", "Bopixel");
                return false;
            }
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

            try
            {
                bool success = true;

                // 相机层配置
                success &= _adapter.SetString("TriggerMode", "On", ParameterLevel.Camera);

                if (!_adapter.SetString("TriggerSource", "LinkTrigger0", ParameterLevel.Camera))
                {
                    success &= _adapter.SetString("TriggerSource", "CXPin", ParameterLevel.Camera);
                }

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
                    _adapter.ExposureCxpMode = false;
                    LogService.Instance.Info($"[{Id}] 已配置为软触发模式 (周期={framePeriodUs}us, 脉宽={exposurePulseUs}us, 脉冲数={pulseNumber})", "Bopixel");
                }

                return success;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[{Id}] 配置软触发模式异常: {ex.Message}", "Bopixel");
                return false;
            }
        }

        /// <summary>
        /// 配置硬触发
        /// </summary>
        /// <param name="inputPort">硬件触发输入端口</param>
        /// <param name="framePeriodUs">触发周期</param>
        /// <param name="exposurePulseUs">设备曝光</param>
        /// <param name="pulseNumber">脉冲数量</param>
        /// <param name="glitchFilterUs">去毛刺时间</param>
        /// <returns></returns>
        public bool ConfigureCxpHardwareTriggerMode(string inputPort = "IIN11",double framePeriodUs = 10000,double exposurePulseUs = 1000,long pulseNumber = 1,double glitchFilterUs = 1.0)
        {
            if (!IsConnected) return false;

            try
            {
                // 先停止采集
                if (IsGrabbing)
                {
                    StopGrabbing();
                }
                bool success = true;

                SetFrameRate(_config.FrameRate);

                // 相机层配置
                success &= _adapter.SetString("TriggerMode", "On", ParameterLevel.Camera);

                if (!_adapter.SetString("TriggerSource", "line0", ParameterLevel.Camera))
                {
                    success &= _adapter.SetString("TriggerSource", "CXPin", ParameterLevel.Camera);
                }

                // 设备层配置 - CXP硬触发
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
                    LogService.Instance.Info($"[{Id}] 已配置为CXP硬触发模式 (端口={inputPort}, 脉冲数={pulseNumber})", "Bopixel");
                }

                return success;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[{Id}] 配置CXP硬触发模式异常: {ex.Message}", "Bopixel");
                return false;
            }
        }

        /// <summary>
        /// 配置为相机IO硬触发模式
        /// </summary>
        public bool ConfigureCameraIoHardwareTriggerMode(string lineSource = "Line0")
        {
            if (!IsConnected) return false;

            try
            {
                if (IsGrabbing)
                {
                    StopGrabbing();
                }

                bool success = true;

                //设备层设置
                success &= _adapter.SetString("DeviceTriggerMode", "Hardware", ParameterLevel.Device);



                // 相机层配置
                success &= SetTriggerActivation(LineInverter.True);
                success &= _adapter.SetString("TriggerMode", "On", ParameterLevel.Camera);
                success &= _adapter.SetString("TriggerSource", lineSource, ParameterLevel.Camera);



                if (success)
                {
                    _config.TriggerMode = TriggerMode.On;
                    _config.TriggerSource = TriggerSource.Line0;
                    LogService.Instance.Info($"[{Id}] 已配置为相机IO硬触发模式 (LineSource={lineSource})", "Bopixel");
                }

                _adapter.SubscribeCallback();

                return success;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"[{Id}] 配置相机IO硬触发模式异常: {ex.Message}", "Bopixel");
                _adapter.ReleaseCallback();
                return false;
            }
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
            return ConfigureCxpHardwareTriggerMode(inputPort, framePeriodUs, exposurePulseUs, pulseNumber, glitchFilterUs);
        }


        /// <summary>
        /// 配置触发激活边沿
        /// </summary>
        public bool SetTriggerActivation(LineInverter lineInverter)
        {
            if (!IsConnected) return false;

            string activationStr = lineInverter switch
            {
                LineInverter.True => "true",
                LineInverter.False => "false",
                _ => "false"
            };

            if (_adapter.SetString("LineInverter", activationStr, ParameterLevel.Camera))
            {
                _config.LineInverter = lineInverter;
                return true;
            }
            return false;
        }

        #endregion

        #region 参数设置 - 曝光与增益

        /// <summary>
        /// 设置曝光时间（微秒）
        /// </summary>
        public bool SetExposureTime(double exposureUs)
        {
            if (!IsConnected) return false;

            // 限制范围
            if (exposureUs < 24) exposureUs = 24;
            if (exposureUs > 1000000) exposureUs = 1000000;

            if (_adapter.SetExposureTime(exposureUs))
            {
                _config.ExposureTime = exposureUs;
                _waitTimeout = (int)(exposureUs / 1000) + 3000; // 更新超时时间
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

            if (_adapter.GetExposureTime(out double value))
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

            // 限制范围
            if (gain < 0) gain = 0;
            if (gain > 140) gain = 140;

            // 设置增益选择器（参考BoPixelSSW5M6X1）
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

        /// <summary>
        /// 设置帧率
        /// </summary>
        public bool SetFrameRate(double frameRate)
        {
            if (!IsConnected) return false;

            if (_adapter.SetFloat("AcquisitionFrameRate", frameRate, ParameterLevel.Camera))
            {
                _config.FrameRate = frameRate;
                return true;
            }
            return false;
        }

        /// <summary>
        /// 获取帧率
        /// </summary>
        public double GetFrameRate()
        {
            if (!IsConnected) return _config.FrameRate;

            if (_adapter.GetFloat("AcquisitionFrameRate", out double value))
            {
                _config.FrameRate = value;
            }
            return _config.FrameRate;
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

        /// <summary>
        /// 设置缓冲数量
        /// </summary>
        public void SetBufferCount(uint count)
        {
            _config.BufferCount = count;
        }

        #endregion

        #region 高级参数访问
        public RoiItem? GetRoiItem()
        {
            return MFTurret?.TurretConfig?.CurrentLens.CurrentItem;
        }


        public bool SetParameter(string feature, long value, ParameterLevel level = ParameterLevel.Camera)
        {
            return _adapter.SetInteger(feature, value, level);
        }

        public bool GetParameter(string feature, out long value, ParameterLevel level = ParameterLevel.Camera)
        {
            return _adapter.GetInteger(feature, out value, level);
        }

        public bool SetParameter(string feature, double value, ParameterLevel level = ParameterLevel.Camera)
        {
            return _adapter.SetFloat(feature, value, level);
        }

        public bool GetParameter(string feature, out double value, ParameterLevel level = ParameterLevel.Camera)
        {
            return _adapter.GetFloat(feature, out value, level);
        }

        public bool SetParameter(string feature, string value, ParameterLevel level = ParameterLevel.Camera)
        {
            return _adapter.SetString(feature, value, level);
        }

        public bool GetParameter(string feature, out string value, ParameterLevel level = ParameterLevel.Camera)
        {
            return _adapter.GetString(feature, out value, level);
        }

        public bool ExecuteCommand(string command, ParameterLevel level = ParameterLevel.Device)
        {
            return _adapter.ExecuteCommand(command, level);
        }

        #endregion

        #region 配置文件

        public bool LoadCameraConfigFile(string filePath)
        {
            if (!IsConnected) return false;
            return _adapter.LoadParametersFromFile(filePath, ParameterLevel.Camera);
        }

        public bool LoadDeviceConfigFile(string filePath)
        {
            if (!IsConnected) return false;
            return _adapter.LoadParametersFromFile(filePath, ParameterLevel.Device);
        }

        #endregion

        #region 信息获取

        public bool GetCameraDetails(out Bopixel.cxp_std_features details)
        {
            return _adapter.GetCameraInfo(out details);
        }

        public bool GetStreamInfo(out Bopixel.cxp_ds_info streamInfo)
        {
            return _adapter.GetDataStreamInfo(out streamInfo);
        }

        #endregion

        #region 事件处理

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
                StopGrabbing();
                Disconnect();
                _adapter.Dispose();
                _grabWaitEvent.Dispose();
                _frameQueue.Dispose();
            }

            _disposed = true;
        }

        public string GetKey()
        {
            return Config.Name;
        }

        ~BopixelCamera()
        {
            Dispose(false);
        }

        #endregion
    }
}