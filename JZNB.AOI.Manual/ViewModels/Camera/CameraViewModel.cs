using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.EFEM;
using Microsoft.Extensions.DependencyInjection;
using PHAI.SEMI.AOI.DAL;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace JZNB.AOI.Manual.ViewModels.Camera
{
    /// <summary>
    /// 相机视图模型 - 配合 FlushBuffer 机制优化版本
    /// </summary>
    public partial class CameraViewModel : ViewModelBase, IDisposable
    {
        #region 私有字段

        /// <summary>
        /// WPF UI线程调度器，用于从后台线程安全更新UI
        /// </summary>
        private readonly Dispatcher _dispatcher;

        /// <summary>
        /// 标记对象是否已被释放，防止重复释放
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// 锁对象，保护 CurrentImage 的线程安全访问
        /// </summary>
        private readonly object _imageLock = new();

        /// <summary>
        /// 帧率计算用的帧计数器，每秒清零
        /// </summary>
        private int _frameCountForFps;

        /// <summary>
        /// 每秒触发一次，计算帧率
        /// </summary>
        private readonly DispatcherTimer _fpsTimer;

        /// <summary>
        /// 每100ms触发，批量更新统计信息到UI
        /// </summary>
        private readonly DispatcherTimer _statsUpdateTimer;

        /// <summary>
        /// 缓存的帧号，等待更新到UI
        /// </summary>
        private long _pendingFrameCount;

        /// <summary>
        /// 缓存的图像宽度
        /// </summary>
        private long _pendingImageWidth;

        /// <summary>
        /// 缓存的图像高度
        /// </summary>
        private long _pendingImageHeight;

        /// <summary>
        /// 标记是否有待更新的统计信息
        /// volatile 确保多线程可见性
        /// </summary>
        private volatile bool _hasPendingStats;

        /// <summary>
        /// 标记是否正在处理帧，防止帧堆积
        /// </summary>
        private volatile bool _isProcessingFrame;

        /// <summary>
        /// ROI自动命名计数器
        /// </summary>
        private int _roiCounter;

        #endregion

        ICameraService ? CameraService;

        /// <summary>
        /// 日志来源标识符
        /// </summary>
        public string LogSource => "CameraViewModel";

        #region 可观察属性 - 相机相关

        /// <summary>
        /// 可用相机列表
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<ICamera> cameras = new();

        /// <summary>
        /// 当前选中的相机
        /// </summary>
        [ObservableProperty]
        private ICamera? _selectedCamera;

        /// <summary>
        /// 当前显示的HALCON图像
        /// </summary>
        [ObservableProperty]
        private HObject? _currentImage;

        /// <summary>
        /// 相机是否已连接
        /// </summary>
        [ObservableProperty]
        private bool _isConnected;

        /// <summary>
        /// 是否正在采集图像
        /// </summary>
        [ObservableProperty]
        private bool _isGrabbing;

        /// <summary>
        /// 状态栏文字
        /// </summary>
        [ObservableProperty]
        private string _statusText = "未连接";

        /// <summary>
        /// 已采集帧数
        /// </summary>
        [ObservableProperty]
        private ulong _frameCount;

        /// <summary>
        /// 实时帧率(fps)
        /// </summary>
        [ObservableProperty]
        private double _frameRate;

        /// <summary>
        /// 图像宽度(像素)
        /// </summary>
        [ObservableProperty]
        private long _imageWidth;

        /// <summary>
        /// 图像高度(像素)
        /// </summary>
        [ObservableProperty]
        private long _imageHeight;

        /// <summary>
        /// 是否正在执行操作（防止重复点击）
        /// </summary>
        [ObservableProperty]
        private bool _isBusy;


        [ObservableProperty]
        private string modelName;

        [ObservableProperty]
        private string serialNumber;
        #endregion

        #region 可观察属性 - 曝光增益

        /// <summary>
        /// 曝光时间
        /// </summary>
        [ObservableProperty]
        private double _exposureTime = 10000;

        /// <summary>
        /// 增益
        /// </summary>
        [ObservableProperty]
        private double _gain = 1.0;

        #endregion

        #region 可观察属性 - 触发参数

        /// <summary>
        /// 触发模式：开/关
        /// </summary>
        [ObservableProperty]
        private TriggerMode _triggerMode = TriggerMode.Off;

        /// <summary>
        /// 触发源：软件/硬件
        /// </summary>
        [ObservableProperty]
        private TriggerSource _triggerSource = TriggerSource.Software;

        /// <summary>
        /// 触发激活方式
        /// </summary>
        [ObservableProperty]
        private TriggerActivation _triggerActivation = TriggerActivation.RisingEdge;

        /// <summary>
        /// 帧周期
        /// </summary>
        [ObservableProperty]
        private double _framePeriod = 10000;

        /// <summary>
        /// 设备曝光
        /// </summary>
        [ObservableProperty]
        private double _deviceExposureTime = 1000;

        /// <summary>
        /// 脉冲数量
        /// </summary>
        [ObservableProperty]
        private long _pulseNumber = 1;

        /// <summary>
        /// 硬件触发输入端口
        /// </summary>
        [ObservableProperty]
        private string _hardwareTriggerInput = "IIN11";

        #endregion

        #region 可观察属性 - ROI相关

        /// <summary>
        /// 当前正在绘制的ROI类型
        /// </summary>
        [ObservableProperty]
        private RoiType _currentRoiType = RoiType.None;

        /// <summary>
        /// ROI列表
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<RoiItem> _roiList = new();

        /// <summary>
        /// 选中的ROI
        /// </summary>
        [ObservableProperty]
        private RoiItem? _selectedRoi;

        /// <summary>
        /// 是否正在绘制ROI
        /// </summary>
        [ObservableProperty]
        private bool _isDrawingRoi;

        /// <summary>
        /// 模板保存路径
        /// </summary>
        [ObservableProperty]
        private string _templateSavePath = "";

        #endregion

        #region 枚举源

        /// <summary>
        /// 触发模式枚举源
        /// </summary>
        public Array TriggerModes => Enum.GetValues(typeof(TriggerMode));

        /// <summary>
        /// 触发源枚举源
        /// </summary>
        public Array TriggerSources => Enum.GetValues(typeof(TriggerSource));

        /// <summary>
        /// 触发激活方式枚举源
        /// </summary>
        public Array TriggerActivations => Enum.GetValues(typeof(TriggerActivation));

        /// <summary>
        /// ROI类型枚举源
        /// </summary>
        public Array RoiTypes => Enum.GetValues(typeof(RoiType));

        /// <summary>
        /// 硬件触发端口选项列表
        /// </summary>
        public ObservableCollection<string> HardwareTriggerPorts { get; } = new()
        {
            "IIN11", "IIN12", "IIN13", "IIN14", "IIN21", "IIN22", "IIN23", "IIN24"
        };

        #endregion

        #region 事件 - 图像和窗口

        /// <summary>
        /// 图像缓冲区写入委托（由View注册）
        /// </summary>
        private Action<HObject>? _writeImageToBuffer;

        /// <summary>
        /// 请求自适应窗口事件
        /// </summary>
        public event Action? OnFitWindowRequested;

        /// <summary>
        /// 请求保存图像事件
        /// </summary>
        public event Func<string, bool>? OnSaveImageRequested;

        #endregion

        #region 事件 - ROI相关

        /// <summary>
        /// 请求绘制ROI事件（带颜色参数）
        /// </summary>
        public event Action<RoiType>? OnDrawRoiRequested;

        /// <summary>
        /// 请求取消绘制ROI事件
        /// </summary>
        public event Action? OnCancelDrawRoiRequested;

        /// <summary>
        /// 请求显示指定ROI事件
        /// </summary>
        public event Action<RoiItem>? OnShowSelectRoiRequested;

        /// <summary>
        /// 请求显示所有ROI事件
        /// </summary>
        public event Action? OnShowAllRoiRequested;

        /// <summary>
        /// 请求隐藏指定ROI事件
        /// </summary>
        public event Action<RoiItem>? OnHideSelectRoiRequested;

        /// <summary>
        /// 请求隐藏所有ROI事件
        /// </summary>
        public event Action? OnHideAllRoiRequested;

        /// <summary>
        /// 请求清除所有ROI事件（从显示中清除）
        /// </summary>
        public event Action? OnClearAllRoiRequested;

        /// <summary>
        /// 请求刷新ROI显示事件
        /// </summary>
        public event Action? OnRefreshRoiDisplayRequested;

        /// <summary>
        /// ROI绘制完成事件
        /// </summary>
        public event Action<RoiItem>? OnRoiDrawCompleted;

        #endregion

        #region 构造函数

        /// <summary>
        /// 构造函数
        /// </summary>
        public CameraViewModel()
        {
            // 获取UI线程调度器
            _dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

            // 帧率计算定时器 - 1秒更新一次
            _fpsTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _fpsTimer.Tick += FpsTimer_Tick;
            _fpsTimer.Start();

            // 统计信息更新定时器 - 100ms更新一次，降低UI刷新频率
            _statsUpdateTimer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };
            _statsUpdateTimer.Tick += StatsUpdateTimer_Tick;
            _statsUpdateTimer.Start();

            CameraService = NavService.Services?.GetRequiredService<ICameraService>();

            // 订阅相机管理器事件

            CameraService.CameraAdded += OnCameraAdded;
            CameraService.CameraRemoved += OnCameraRemoved;
            CameraService.GlobalFrameArrived += OnGlobalFrameArrived;
            CameraService.GlobalErrorOccurred += OnGlobalErrorOccurred;


            _dispatcher.Invoke(() =>
            {
                Cameras.Clear();
                foreach (var camera in CameraService.GetAllCameras())
                {
                    Cameras.Add(camera);
                }

                if (Cameras.Count > 0 && SelectedCamera == null)
                {
                    SelectedCamera = Cameras[0];
                }
            });

        }

        #endregion

        #region 属性变更处理

        /// <summary>
        /// 当选择的相机变化时事件
        /// </summary>
        partial void OnSelectedCameraChanged(ICamera? value)
        {
            if (value == null) return;

            // 同步连接状态
            IsConnected = value.IsConnected;
            // 同步采集状态
            IsGrabbing = value.IsGrabbing;
            // 更新状态栏
            UpdateStatusText();
            // 加载相机参数
            LoadParametersFromCamera(value);
        }

        /// <summary>
        /// 当选中的ROI变化时
        /// </summary>
        partial void OnSelectedRoiChanged(RoiItem? value)
        {
            // 取消其他ROI的选中状态
            foreach (var roi in RoiList)
            {
                roi.IsSelected = roi == value;
            }

            // 如果选中了ROI，高亮显示
            if (value != null && value.IsVisible)
            {
                OnShowSelectRoiRequested?.Invoke(value);
            }

            // 刷新显示
            OnRefreshRoiDisplayRequested?.Invoke();
        }


        /// <summary>
        /// 加载相机参数
        /// </summary>
        private void LoadParametersFromCamera(ICamera camera)
        {
            var config = camera.Config;

            // 加载基本参数，如果配置无效则使用默认值
            ExposureTime = config.ExposureTime > 0 ? config.ExposureTime : 10000;
            Gain = config.Gain > 0 ? config.Gain : 1.0;
            TriggerMode = config.TriggerMode;
            TriggerSource = config.TriggerSource;
            TriggerActivation = config.TriggerActivation;
            ImageWidth = config.Width;
            ImageHeight = config.Height;
            ModelName = config.ModelName;
            SerialNumber = config.SerialNumber;

            // 如果是博视像相机，加载额外参数
            if (camera is BopixelCamera bopixelCamera)
            {
                var bConfig = bopixelCamera.BopixelConfig;
                FramePeriod = bConfig.DeviceFramePeriod;
                DeviceExposureTime = bConfig.DeviceExposureTime;
                PulseNumber = bConfig.DevicePulseNumber;
                HardwareTriggerInput = bConfig.HardwareTriggerInput;
            }
        }

        #endregion

        #region 相机控制命令

        /// <summary>
        /// 刷新相机列表
        /// </summary>
        [RelayCommand]
        private async Task RefreshCamerasAsync()
        {
            if (IsBusy) return;

            try
            {
                IsBusy = true;

                await Task.Run(() =>
                {
                    //CameraManager.Instance.EnumerateAllDevices();
                });

                _dispatcher.Invoke(() =>
                {
                    Cameras.Clear();
                    foreach (var camera in CameraService.GetAllCameras())
                    {
                        Cameras.Add(camera);
                    }

                    if (Cameras.Count > 0 && SelectedCamera == null)
                    {
                        SelectedCamera = Cameras[0];
                    }
                });
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 创建博视像相机
        /// </summary>
        [RelayCommand]
        private void CreateBopixelCamera()
        {
            // 预留接口
        }

        /// <summary>
        /// 连接相机
        /// </summary>
        [RelayCommand]
        private async Task ConnectAsync()
        {
            if (SelectedCamera == null || IsBusy) return;

            try
            {
                IsBusy = true;
                bool result = await Task.Run(() => SelectedCamera.Connect());

                if (result)
                {
                    IsConnected = true;
                    LoadParametersFromCamera(SelectedCamera);
                }
                else
                {
                    MessageBox.Show("相机连接失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                UpdateStatusText();
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        [RelayCommand]
        private async Task DisconnectAsync()
        {
            if (SelectedCamera == null || IsBusy) return;

            try
            {
                IsBusy = true;
                bool result = await Task.Run(() => SelectedCamera.Disconnect());

                if (result)
                {
                    IsConnected = false;
                    IsGrabbing = false;
                }

                UpdateStatusText();
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 开始采集
        /// </summary>
        [RelayCommand]
        private async Task StartGrabAsync()
        {
            if (SelectedCamera == null || !IsConnected || IsBusy) return;

            try
            {
                IsBusy = true;
                FrameCount = 0;
                Interlocked.Exchange(ref _frameCountForFps, 0);

                bool result = await Task.Run(() => SelectedCamera.StartGrabbing());

                if (result)
                {
                    IsGrabbing = true;
                }
                else
                {
                    MessageBox.Show("启动采集失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                UpdateStatusText();
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 停止采集
        /// </summary>
        [RelayCommand]
        private async Task StopGrabAsync()
        {
            if (SelectedCamera == null || IsBusy) return;

            try
            {
                IsBusy = true;
                bool result = await Task.Run(() => SelectedCamera.StopGrabbing());

                if (result)
                {
                    IsGrabbing = false;
                }

                UpdateStatusText();
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 软触发
        /// </summary>
        [RelayCommand]
        private void SoftTrigger()
        {
            if (SelectedCamera == null || !IsGrabbing) return;
            SelectedCamera.TriggerOnce();
        }

        #endregion

        #region 参数设置命令

        /// <summary>
        /// 应用曝光
        /// </summary>
        [RelayCommand]
        private void ApplyExposure()
        {
            if (!IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    if (!bopixelCamera.SetExposureTime(ExposureTime))
                    {
                        MessageBox.Show("设置曝光时间失败", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                        LogService.Instance.Error($"设置曝光时间失败: {ExposureTime}", LogSource);
                    }
                    break;
            }
        }

        /// <summary>
        /// 应用增益
        /// </summary>
        [RelayCommand]
        private void ApplyGain()
        {
            if (!IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    if (!bopixelCamera.SetGain(Gain))
                    {
                        MessageBox.Show("设置增益失败", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                        LogService.Instance.Error($"设置增益失败: {Gain}", LogSource);
                    }
                    break;
            }
        }

        /// <summary>
        /// 自由运行模式
        /// </summary>
        [RelayCommand]
        private void ConfigureFreeRun()
        {
            if (!IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    if (bopixelCamera.ConfigureFreeRunMode())
                    {
                        TriggerMode = TriggerMode.Off;
                    }
                    break;
            }
        }

        /// <summary>
        /// 软触发模式
        /// </summary>
        [RelayCommand]
        private void ConfigureSoftwareTrigger()
        {
            if (!IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    if (bopixelCamera.ConfigureSoftwareTriggerMode(FramePeriod, DeviceExposureTime, PulseNumber))
                    {
                        TriggerMode = TriggerMode.On;
                        TriggerSource = TriggerSource.Software;
                    }
                    break;
            }
        }

        /// <summary>
        /// 硬触发模式
        /// </summary>
        [RelayCommand]
        private void ConfigureHardwareTrigger()
        {
            if (!IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    if (bopixelCamera.ConfigureHardwareTriggerMode(HardwareTriggerInput, FramePeriod, DeviceExposureTime, PulseNumber))
                    {
                        TriggerMode = TriggerMode.On;
                        TriggerSource = TriggerSource.Hardware;
                    }
                    break;
            }
        }

        /// <summary>
        /// 读取参数
        /// </summary>
        [RelayCommand]
        private void ReadParameters()
        {
            if (!IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    ExposureTime = bopixelCamera.GetExposureTime();
                    Gain = bopixelCamera.GetGain();
                    var roi = bopixelCamera.GetRoi();
                    ImageWidth = roi.Width;
                    ImageHeight = roi.Height;
                    break;
            }
        }

        /// <summary>
        /// 保存参数
        /// </summary>
        [RelayCommand]
        private void SaveParameters()
        {
            if (!IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    CameraService.SaveCameraConfig(SelectedCamera.Config);
                    break;
            }
        }

        #endregion

        #region 图像显示命令

        /// <summary>
        /// 自适应窗口
        /// </summary>
        [RelayCommand]
        private void FitWindow()
        {
            OnFitWindowRequested?.Invoke();
        }

        /// <summary>
        /// 保存图像
        /// </summary>
        [RelayCommand]
        private void SaveImage()
        {
            if (CurrentImage == null) return;

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "BMP图像|*.bmp|PNG图像|*.png|JPEG图像|*.jpg|TIFF图像|*.tiff|所有文件|*.*",
                DefaultExt = ".bmp",
                FileName = $"Image_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (dialog.ShowDialog() == true)
            {
                bool success = OnSaveImageRequested?.Invoke(dialog.FileName) ?? false;
                if (success)
                {
                    MessageBox.Show("图像保存成功", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("图像保存失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// 加载图像
        /// </summary>
        [RelayCommand]
        private void LoadImage()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "图像文件|*.bmp;*.png;*.jpg;*.jpeg;*.tiff;*.tif|所有文件|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    HOperatorSet.ReadImage(out HObject image, dialog.FileName);

                    lock (_imageLock)
                    {
                        CurrentImage?.Dispose();
                        CurrentImage = image;
                    }

                    HOperatorSet.GetImageSize(image, out HTuple width, out HTuple height);
                    ImageWidth = width.I;
                    ImageHeight = height.I;

                    //使用缓冲区写入方法
                    _writeImageToBuffer?.Invoke(image);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载图像失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        #endregion

        #region ROI 绘制命令

        /// <summary>
        /// 绘制矩形ROI
        /// </summary>
        [RelayCommand]
        private void DrawRectangle()
        {
            StartDrawRoi(RoiType.Rectangle);
        }

        /// <summary>
        /// 绘制旋转矩形ROI
        /// </summary>
        [RelayCommand]
        private void DrawRotatedRectangle()
        {
            StartDrawRoi(RoiType.RotatedRectangle);
        }

        /// <summary>
        /// 绘制圆形ROI
        /// </summary>
        [RelayCommand]
        private void DrawCircle()
        {
            StartDrawRoi(RoiType.Circle);
        }

        /// <summary>
        /// 绘制椭圆ROI
        /// </summary>
        [RelayCommand]
        private void DrawEllipse()
        {
            StartDrawRoi(RoiType.Ellipse);
        }

        /// <summary>
        /// 绘制多边形ROI
        /// </summary>
        [RelayCommand]
        private void DrawPolygon()
        {
            StartDrawRoi(RoiType.Polygon);
        }

        /// <summary>
        /// 绘制自由区域ROI
        /// </summary>
        [RelayCommand]
        private void DrawFreeRegion()
        {
            StartDrawRoi(RoiType.FreeRegion);
        }

        /// <summary>
        /// 开始绘制ROI的统一入口
        /// </summary>
        private void StartDrawRoi(RoiType roiType)
        {
            if (CurrentImage == null)
            {
                MessageBox.Show("请先获取或加载图像", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (IsDrawingRoi)
            {
                MessageBox.Show("正在绘制ROI，请完成或取消当前绘制", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            CurrentRoiType = roiType;
            IsDrawingRoi = true;

            // 触发事件时传递当前绘制颜色
            OnDrawRoiRequested?.Invoke(roiType);
        }

        /// <summary>
        /// 取消绘制ROI
        /// </summary>
        [RelayCommand]
        private void CancelDrawRoi()
        {
            IsDrawingRoi = false;
            CurrentRoiType = RoiType.None;
            OnCancelDrawRoiRequested?.Invoke();
        }

        #endregion

        #region ROI 显示/隐藏命令

        /// <summary>
        /// 显示选中的ROI
        /// </summary>
        [RelayCommand]
        private void ShowSelectedRoi()
        {
            if (SelectedRoi == null)
            {
                MessageBox.Show("请先选择一个ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SelectedRoi.IsVisible = true;
            OnPropertyChanged(nameof(RoiList));
            OnShowSelectRoiRequested?.Invoke(SelectedRoi);
            OnRefreshRoiDisplayRequested?.Invoke();
        }

        /// <summary>
        /// 显示所有ROI
        /// </summary>
        [RelayCommand]
        private void ShowAllRoi()
        {
            if (RoiList.Count == 0)
            {
                MessageBox.Show("没有可显示的ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            foreach (var roi in RoiList)
            {
                roi.IsVisible = true;
            }

            OnPropertyChanged(nameof(RoiList));
            OnShowAllRoiRequested?.Invoke();
            OnRefreshRoiDisplayRequested?.Invoke();
        }

        /// <summary>
        /// 隐藏选中的ROI
        /// </summary>
        [RelayCommand]
        private void HideSelectedRoi()
        {
            if (SelectedRoi == null)
            {
                MessageBox.Show("请先选择一个ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SelectedRoi.IsVisible = false;
            OnPropertyChanged(nameof(RoiList));
            OnHideSelectRoiRequested?.Invoke(SelectedRoi);
            OnRefreshRoiDisplayRequested?.Invoke();
        }

        /// <summary>
        /// 隐藏所有ROI
        /// </summary>
        [RelayCommand]
        private void HideAllRoi()
        {
            if (RoiList.Count == 0)
            {
                MessageBox.Show("没有可隐藏的ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            foreach (var roi in RoiList)
            {
                roi.IsVisible = false;
            }

            OnPropertyChanged(nameof(RoiList));
            OnHideAllRoiRequested?.Invoke();
            OnRefreshRoiDisplayRequested?.Invoke();
        }

        /// <summary>
        /// 切换选中ROI的可见性
        /// </summary>
        [RelayCommand]
        private void ToggleSelectedRoiVisibility()
        {
            if (SelectedRoi == null)
            {
                MessageBox.Show("请先选择一个ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SelectedRoi.IsVisible = !SelectedRoi.IsVisible;
            OnPropertyChanged(nameof(RoiList));
            OnRefreshRoiDisplayRequested?.Invoke();
        }

        #endregion

        #region ROI 删除命令

        /// <summary>
        /// 删除选中的ROI
        /// </summary>
        [RelayCommand]
        private void DeleteSelectedRoi()
        {
            if (SelectedRoi == null)
            {
                MessageBox.Show("请先选择要删除的ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show($"确定要删除 '{SelectedRoi.Name}' 吗？", "确认删除",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                var roiToDelete = SelectedRoi;
                RoiList.Remove(roiToDelete);
                roiToDelete.Dispose();
                SelectedRoi = RoiList.Count > 0 ? RoiList[0] : null;
                OnRefreshRoiDisplayRequested?.Invoke();
            }
        }

        /// <summary>
        /// 删除所有ROI
        /// </summary>
        [RelayCommand]
        private void ClearAllRoi()
        {
            if (RoiList.Count == 0)
            {
                MessageBox.Show("没有可删除的ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show($"确定要删除所有 {RoiList.Count} 个ROI吗？", "确认删除",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                foreach (var roi in RoiList)
                {
                    roi.Dispose();
                }
                RoiList.Clear();
                SelectedRoi = null;
                _roiCounter = 0;
                OnClearAllRoiRequested?.Invoke();
                OnRefreshRoiDisplayRequested?.Invoke();
            }
        }

        /// <summary>
        /// 删除指定的ROI
        /// </summary>
        public void DeleteRoi(RoiItem roi)
        {
            if (roi == null || !RoiList.Contains(roi)) return;

            RoiList.Remove(roi);
            roi.Dispose();

            if (SelectedRoi == roi)
            {
                SelectedRoi = RoiList.Count > 0 ? RoiList[0] : null;
            }

            OnRefreshRoiDisplayRequested?.Invoke();
        }

        /// <summary>
        /// 根据名称删除ROI
        /// </summary>
        public bool DeleteRoiByName(string name)
        {
            var roi = RoiList.FirstOrDefault(r => r.Name == name);
            if (roi != null)
            {
                DeleteRoi(roi);
                return true;
            }
            return false;
        }

        #endregion

        #region ROI 其他操作命令

        /// <summary>
        /// 设置ROI颜色
        /// </summary>
        [RelayCommand]
        private void SetRoiColor(string? color)
        {
            if (SelectedRoi == null || string.IsNullOrEmpty(color)) return;

            SelectedRoi.Color = color;
            OnRefreshRoiDisplayRequested?.Invoke();
        }

        /// <summary>
        /// 复制选中的ROI
        /// </summary>
        [RelayCommand]
        private void DuplicateSelectedRoi()
        {
            if (SelectedRoi == null)
            {
                MessageBox.Show("请先选择要复制的ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var clonedRoi = SelectedRoi.Clone();
            AddRoi(clonedRoi);
        }

        /// <summary>
        /// 移动ROI到顶层
        /// </summary>
        [RelayCommand]
        private void MoveRoiToTop()
        {
            if (SelectedRoi == null || RoiList.Count <= 1) return;

            var roi = SelectedRoi;
            RoiList.Remove(roi);
            RoiList.Add(roi);
            SelectedRoi = roi;
            OnRefreshRoiDisplayRequested?.Invoke();
        }

        /// <summary>
        /// 移动ROI到底层
        /// </summary>
        [RelayCommand]
        private void MoveRoiToBottom()
        {
            if (SelectedRoi == null || RoiList.Count <= 1) return;

            var roi = SelectedRoi;
            RoiList.Remove(roi);
            RoiList.Insert(0, roi);
            SelectedRoi = roi;
            OnRefreshRoiDisplayRequested?.Invoke();
        }

        #endregion

        #region ROI 管理方法

        /// <summary>
        /// 添加ROI
        /// </summary>
        public void AddRoi(RoiItem roi)
        {
            if (roi == null) return;

            // 自动命名
            if (string.IsNullOrEmpty(roi.Name))
            {
                _roiCounter++;
                roi.Name = $"ROI_{_roiCounter:D3}";
            }

            // 确保名称唯一
            while (RoiList.Any(r => r.Name == roi.Name))
            {
                _roiCounter++;
                roi.Name = $"ROI_{_roiCounter:D3}";
            }

            RoiList.Add(roi);
            SelectedRoi = roi;
            IsDrawingRoi = false;
            CurrentRoiType = RoiType.None;

            // 触发事件
            OnRoiDrawCompleted?.Invoke(roi);
            OnRefreshRoiDisplayRequested?.Invoke();
        }

        /// <summary>
        /// 取消ROI绘制
        /// </summary>
        public void CancelRoiDrawing()
        {
            IsDrawingRoi = false;
            CurrentRoiType = RoiType.None;
        }

        /// <summary>
        /// 获取可见的ROI列表
        /// </summary>
        public IEnumerable<RoiItem> GetVisibleRois()
        {
            return RoiList.Where(r => r.IsVisible);
        }

        /// <summary>
        /// 根据名称查找ROI
        /// </summary>
        public RoiItem? FindRoiByName(string name)
        {
            return RoiList.FirstOrDefault(r => r.Name == name);
        }

        #endregion

        #region ROI 文件操作命令

        /// <summary>
        /// 保存ROI到文件
        /// </summary>
        [RelayCommand]
        private void SaveRoi()
        {
            if (RoiList.Count == 0)
            {
                MessageBox.Show("没有可保存的ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "ROI文件|*.roi|所有文件|*.*",
                DefaultExt = ".roi",
                FileName = $"ROI_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    SaveRoiToFile(dialog.FileName);
                    MessageBox.Show($"成功保存 {RoiList.Count} 个ROI", "保存成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"保存ROI失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    LogService.Instance.Error($"保存ROI失败: {ex}", LogSource);
                }
            }
        }

        /// <summary>
        /// 从文件加载ROI
        /// </summary>
        [RelayCommand]
        private void LoadRoi()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "ROI文件|*.roi|所有文件|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    int loadedCount = LoadRoiFromFile(dialog.FileName);
                    MessageBox.Show($"成功加载 {loadedCount} 个ROI", "加载成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    OnRefreshRoiDisplayRequested?.Invoke();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载ROI失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    LogService.Instance.Error($"加载ROI失败: {ex}", LogSource);
                }
            }
        }

        /// <summary>
        /// 保存ROI到文件
        /// </summary>
        private void SaveRoiToFile(string filePath)
        {
            string? baseDir = Path.GetDirectoryName(filePath);

            using var writer = new StreamWriter(filePath);
            writer.WriteLine($"# ROI File - Created: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            writer.WriteLine($"ROI_COUNT:{RoiList.Count}");
            writer.WriteLine();

            foreach (var roi in RoiList)
            {
                writer.WriteLine($"[ROI]");
                writer.WriteLine($"TYPE:{roi.Roitype}");
                writer.WriteLine($"NAME:{roi.Name}");
                writer.WriteLine($"COLOR:{roi.Color}");
                writer.WriteLine($"VISIBLE:{roi.IsVisible}");
                writer.WriteLine($"LINEWIDTH:{roi.LineWidth}");
                writer.WriteLine($"DESCRIPTION:{roi.Description}");

                switch (roi.Roitype)
                {
                    case RoiType.Rectangle:
                        writer.WriteLine($"ROW1:{roi.Row1:F6}");
                        writer.WriteLine($"COL1:{roi.Col1:F6}");
                        writer.WriteLine($"ROW2:{roi.Row2:F6}");
                        writer.WriteLine($"COL2:{roi.Col2:F6}");
                        break;

                    case RoiType.RotatedRectangle:
                        writer.WriteLine($"ROW:{roi.Row:F6}");
                        writer.WriteLine($"COL:{roi.Col:F6}");
                        writer.WriteLine($"PHI:{roi.Phi:F6}");
                        writer.WriteLine($"LENGTH1:{roi.Length1:F6}");
                        writer.WriteLine($"LENGTH2:{roi.Length2:F6}");
                        break;

                    case RoiType.Circle:
                        writer.WriteLine($"ROW:{roi.Row:F6}");
                        writer.WriteLine($"COL:{roi.Col:F6}");
                        writer.WriteLine($"RADIUS:{roi.Radius:F6}");
                        break;

                    case RoiType.Ellipse:
                        writer.WriteLine($"ROW:{roi.Row:F6}");
                        writer.WriteLine($"COL:{roi.Col:F6}");
                        writer.WriteLine($"PHI:{roi.Phi:F6}");
                        writer.WriteLine($"RADIUS1:{roi.Radius1:F6}");
                        writer.WriteLine($"RADIUS2:{roi.Radius2:F6}");
                        break;

                    case RoiType.Polygon:
                        if (roi.Rows != null && roi.Cols != null)
                        {
                            writer.WriteLine($"ROWS:{string.Join(",", roi.Rows.Select(r => r.ToString("F6")))}");
                            writer.WriteLine($"COLS:{string.Join(",", roi.Cols.Select(c => c.ToString("F6")))}");
                        }
                        break;

                    case RoiType.FreeRegion:
                        if (roi.Region != null && !string.IsNullOrEmpty(baseDir))
                        {
                            string regionFileName = $"{Path.GetFileNameWithoutExtension(filePath)}_region_{roi.Name}.hobj";
                            string regionFilePath = Path.Combine(baseDir, regionFileName);
                            HOperatorSet.WriteRegion(roi.Region, regionFilePath);
                            writer.WriteLine($"REGION_FILE:{regionFileName}");
                        }
                        break;
                }

                writer.WriteLine($"[/ROI]");
                writer.WriteLine();
            }
        }

        /// <summary>
        /// 从文件加载ROI
        /// </summary>
        private int LoadRoiFromFile(string filePath)
        {
            // 询问是否清除现有ROI
            if (RoiList.Count > 0)
            {
                var result = MessageBox.Show("是否清除现有的ROI后再加载？\n\n是 - 清除后加载\n否 - 追加到现有列表",
                    "加载选项", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);

                if (result == MessageBoxResult.Cancel) return 0;

                if (result == MessageBoxResult.Yes)
                {
                    foreach (var roi in RoiList)
                    {
                        roi.Dispose();
                    }
                    RoiList.Clear();
                    _roiCounter = 0;
                }
            }

            int loadedCount = 0;
            string? baseDir = Path.GetDirectoryName(filePath);

            using var reader = new StreamReader(filePath);
            string? line;
            RoiItem? currentRoi = null;
            bool inRoiBlock = false;

            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                if (line == "[ROI]")
                {
                    currentRoi = new RoiItem();
                    inRoiBlock = true;
                    continue;
                }

                if (line == "[/ROI]" && currentRoi != null)
                {
                    bool success = false;

                    if (currentRoi.Roitype == RoiType.FreeRegion)
                    {
                        success = currentRoi.Region != null;
                    }
                    else
                    {
                        success = currentRoi.RebuildRegion();
                    }

                    if (success)
                    {
                        // 确保名称唯一
                        string baseName = currentRoi.Name;
                        int suffix = 1;
                        while (RoiList.Any(r => r.Name == currentRoi.Name))
                        {
                            currentRoi.Name = $"{baseName}_{suffix++}";
                        }

                        RoiList.Add(currentRoi);
                        loadedCount++;
                    }
                    else
                    {
                        currentRoi.Dispose();
                    }

                    currentRoi = null;
                    inRoiBlock = false;
                    continue;
                }

                if (!inRoiBlock || currentRoi == null) continue;

                // 解析属性
                int colonIndex = line.IndexOf(':');
                if (colonIndex <= 0) continue;

                string key = line.Substring(0, colonIndex).Trim();
                string value = line.Substring(colonIndex + 1).Trim();

                try
                {
                    switch (key)
                    {
                        case "TYPE":
                            currentRoi.Roitype = Enum.Parse<RoiType>(value);
                            break;
                        case "NAME":
                            currentRoi.Name = value;
                            break;
                        case "COLOR":
                            currentRoi.Color = value;
                            break;
                        case "VISIBLE":
                            currentRoi.IsVisible = bool.Parse(value);
                            break;
                        case "LINEWIDTH":
                            currentRoi.LineWidth = int.Parse(value);
                            break;
                        case "DESCRIPTION":
                            currentRoi.Description = value;
                            break;
                        case "ROW1":
                            currentRoi.Row1 = double.Parse(value);
                            break;
                        case "COL1":
                            currentRoi.Col1 = double.Parse(value);
                            break;
                        case "ROW2":
                            currentRoi.Row2 = double.Parse(value);
                            break;
                        case "COL2":
                            currentRoi.Col2 = double.Parse(value);
                            break;
                        case "ROW":
                            currentRoi.Row = double.Parse(value);
                            break;
                        case "COL":
                            currentRoi.Col = double.Parse(value);
                            break;
                        case "PHI":
                            currentRoi.Phi = double.Parse(value);
                            break;
                        case "LENGTH1":
                            currentRoi.Length1 = double.Parse(value);
                            break;
                        case "LENGTH2":
                            currentRoi.Length2 = double.Parse(value);
                            break;
                        case "RADIUS":
                            currentRoi.Radius = double.Parse(value);
                            break;
                        case "RADIUS1":
                            currentRoi.Radius1 = double.Parse(value);
                            break;
                        case "RADIUS2":
                            currentRoi.Radius2 = double.Parse(value);
                            break;
                        case "ROWS":
                            currentRoi.Rows = value.Split(',').Select(double.Parse).ToArray();
                            break;
                        case "COLS":
                            currentRoi.Cols = value.Split(',').Select(double.Parse).ToArray();
                            break;
                        case "REGION_FILE":
                            if (!string.IsNullOrEmpty(baseDir))
                            {
                                string regionPath = Path.Combine(baseDir, value);
                                if (File.Exists(regionPath))
                                {
                                    HOperatorSet.ReadRegion(out HObject region, regionPath);
                                    currentRoi.Region = region;
                                }
                            }
                            break;
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Warn($"解析ROI属性失败: {key}={value}, 错误: {ex.Message}", LogSource);
                }
            }

            // 更新计数器
            _roiCounter = RoiList.Count;

            return loadedCount;
        }

        #endregion

        #region 模板操作命令

        /// <summary>
        /// 保存模板
        /// </summary>
        [RelayCommand]
        private void SaveTemplate()
        {
            if (CurrentImage == null)
            {
                MessageBox.Show("请先获取图像", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (RoiList.Count == 0)
            {
                MessageBox.Show("请先绘制ROI区域", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Shape Model|*.shm|所有文件|*.*",
                DefaultExt = ".shm",
                FileName = $"Template_{RoiList.ToString()}_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    List<RoiItem> roiItems = RoiList.ToList();
                    SaveTemplateToFile(dialog.FileName, roiItems);
                    TemplateSavePath = dialog.FileName;
                    MessageBox.Show("模板保存成功", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"保存模板失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    LogService.Instance.Error($"保存模板失败: {ex}", LogSource);
                }
            }
        }

        /// <summary>
        /// 保存模板到文件（一次性合并所有ROI区域，无需循环）
        /// </summary>
        /// <param name="filePath">保存路径</param>
        /// <param name="roiList">所有需要合并的ROI列表</param>
        private void SaveTemplateToFile(string filePath, List<RoiItem> roiList)
        {
            if (CurrentImage == null || roiList == null || roiList.Count == 0)
            {
                LogService.Instance.Warn("保存模板失败：图像为空或ROI列表为空", LogSource);
                return;
            }

            // 1. 过滤有效ROI（关键修改：用CountObj判断区域是否为空）
            var validRoiRegions = roiList
                .Where(roi => roi.IsVisible && roi.Region != null) // 先判断Region非空
                .Select(roi => new { Roi = roi, Region = roi.Region })
                .Where(x =>
                {
                    // 用Halcon的CountObj算子判断区域是否为空：对象数量>0则非空
                    HOperatorSet.CountObj(x.Region, out HTuple objCount);
                    return objCount > 0; // objCount=0 → 区域为空，过滤掉
                })
                .Select(x => x.Region)
                .ToList();

            if (validRoiRegions.Count == 0)
            {
                throw new Exception("无有效可见的ROI区域，无法合并创建模板");
            }

            lock (_imageLock)
            {
                HObject mergedRegion = null;
                HObject reducedImage = null;

                try
                {
                    // 2. 一次性合并所有区域（空区域初始化 + 批量合并）
                    HOperatorSet.GenEmptyRegion(out mergedRegion);
                    foreach (var region in validRoiRegions)
                    {
                        HOperatorSet.Union1(region, out mergedRegion);
                    }

                    // 3. 检查合并后的区域是否为空（关键修改：用CountObj判断）
                    HOperatorSet.CountObj(mergedRegion, out HTuple mergedObjCount);
                    if (mergedObjCount == 0)
                    {
                        throw new Exception("ROI区域合并后为空，无法创建模板");
                    }

                    // 4. 缩小区域 + 创建模板（原有逻辑不变）
                    HOperatorSet.ReduceDomain(CurrentImage, mergedRegion, out reducedImage);

                    HOperatorSet.CreateShapeModel(reducedImage, "auto",
                        -0.39, 0.79, "auto", "auto", "use_polarity",
                        "auto", "auto", out HTuple modelId);

                    HOperatorSet.WriteShapeModel(modelId, filePath);
                    LogService.Instance.Info($"模板保存成功，一次性合并 {validRoiRegions.Count} 个ROI区域", LogSource);

                    HOperatorSet.ClearShapeModel(modelId);
                }
                finally
                {
                    // 释放Halcon对象，避免内存泄漏
                    mergedRegion?.Dispose();
                    reducedImage?.Dispose();
                }
            }
        }

        #endregion

        #region 相机管理器事件处理

        private void OnCameraAdded(object? sender, ICamera camera)
        {
            _dispatcher.BeginInvoke(() =>
            {
                if (!Cameras.Contains(camera))
                {
                    Cameras.Add(camera);
                }
            });
        }

        private void OnCameraRemoved(object? sender, string cameraName)
        {
            _dispatcher.BeginInvoke(() =>
            {
                var camera = FindCameraByName(cameraName);
                if (camera != null)
                {
                    Cameras.Remove(camera);
                    if (SelectedCamera == camera)
                    {
                        SelectedCamera = Cameras.Count > 0 ? Cameras[0] : null;
                    }
                }
            });
        }

        /// <summary>
        /// 全局帧到达事件处理 - 核心性能优化
        /// </summary>
        private void OnGlobalFrameArrived(object? sender, FrameGrabbedEventArgs e)
        {
            if (SelectedCamera == null || e.CameraName != SelectedCamera.Config.Name)
                return;

            // 防止帧堆积
            if (_isProcessingFrame)
                return;

            try
            {
                _isProcessingFrame = true;
                ProcessFrame(e.Frame);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"处理帧异常: {ex.Message}", LogSource);
            }
            finally
            {
                _isProcessingFrame = false;
            }
        }

        private void OnGlobalErrorOccurred(object? sender, CameraErrorEvents e)
        {
            _dispatcher.BeginInvoke(() =>
            {
                StatusText = $"错误: {e.ErrorMessage}";
            });
        }

        /// <summary>
        /// 处理帧数据
        /// </summary>
        private void ProcessFrame(FrameData frame)
        {
            if (frame?.Data == null || !frame.IsValid) return;

            try
            {
                _isProcessingFrame = true;

                // 1. 转换为Halcon图像
                HObject newImage = ConvertToHObject(frame);

                // 直接写入View的缓冲区（同步调用，内部会复制）
                //    Write返回时，缓冲区已持有独立副本，与newImage解耦
                _writeImageToBuffer?.Invoke(newImage);

                // 3. 更新CurrentImage（用于保存图像等功能）
                lock (_imageLock)
                {
                    CurrentImage?.Dispose();  // 释放旧图像
                    CurrentImage = newImage;   // 保留新图像引用
                }

                // 4. 更新统计信息（线程安全）
                Interlocked.Exchange(ref _pendingFrameCount, (long)frame.FrameId);
                Interlocked.Exchange(ref _pendingImageWidth, frame.Width);
                Interlocked.Exchange(ref _pendingImageHeight, frame.Height);
                _hasPendingStats = true;

                Interlocked.Increment(ref _frameCountForFps);

                // 5. ★ 不再触发异步事件！★
                // OnImageUpdated?.Invoke(newImage);  // 删除或注释掉
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"转换图像异常: {ex.Message}", LogSource);
            }
            finally
            {
                _isProcessingFrame = false;
            }
        }

        /// <summary>
        /// 转换为HALCON图像对象
        /// </summary>
        private HObject ConvertToHObject(FrameData frame)
        {
            HObject image = new HObject();

            int width = (int)frame.Width;
            int height = (int)frame.Height;
            long pixelFormat = frame.PixelFormat;

            //固定像素数据的内存地址（关键：避免垃圾回收移动内存）
            // .NET 提供的 "内存句柄" 工具，用于固定内存地址；
            //frame.Data → 要固定的内存对象（即像素数据缓冲区）
            //GCHandleType.Pinned → 固定模式，告知 GC "不要移动这个对象的内存地址"
            var handle = System.Runtime.InteropServices.GCHandle.Alloc(
                frame.Data,
                System.Runtime.InteropServices.GCHandleType.Pinned);

            try
            {
                //返回被固定对象（frame.Data）的内存起始地址（IntPtr 类型，即指针）
                IntPtr dataPtr = handle.AddrOfPinnedObject();

                // Mono8 格式（黑白 8 位图像）
                if (pixelFormat == (long)PixelFormat.Mono8 || pixelFormat == 0x01080001)
                {
                    //创建 "单通道" 图像（适合黑白图像） 
                    //"byte"：像素数据类型 —— 表示每个像素占 1 字节（8 位），对应 Mono8
                    HOperatorSet.GenImage1(out image, "byte", width, height, dataPtr);
                }
                //Mono10/Mono12 格式（黑白 10 位 / 12 位图像）
                else if (pixelFormat == (long)PixelFormat.Mono10 ||
                         pixelFormat == (long)PixelFormat.Mono12 ||
                         pixelFormat == 0x01100003 ||
                         pixelFormat == 0x01100005)
                {
                    //uint2" → 像素数据类型为 "无符号 2 字节"（16 位）
                    HOperatorSet.GenImage1(out image, "uint2", width, height, dataPtr);
                }
                // RGB8 格式（彩色 24 位图像）
                else if (pixelFormat == (long)PixelFormat.RGB8 || pixelFormat == 0x02180014)
                {
                    // HOperatorSet.GenImageInterleaved：创建 "交错式彩色图像"（适合 RGB/BGR 这类按像素顺序存储的彩色格式）
                    //参数1：out图像  参数2：图像数据指针  参数3：像素通道顺序  参数6：行对其方式 -1 默认对其 参数7：每个通道占1字节
                    HOperatorSet.GenImageInterleaved(out image, dataPtr, "rgb",
                        width, height, -1, "byte", width, height, 0, 0, -1, 0);
                }
                // BGR8 格式（彩色 24 位图像，通道顺序反转）
                else if (pixelFormat == (long)PixelFormat.BGR8 || pixelFormat == 0x02180015)
                {
                    //告知 Halcon 像素通道顺序是 B→G→R（部分相机输出 BGR 格式，需对应解析）
                    HOperatorSet.GenImageInterleaved(out image, dataPtr, "bgr",
                        width, height, -1, "byte", width, height, 0, 0, -1, 0);
                }
                // BayerRG8 格式（拜耳阵列图像）
                else if (pixelFormat == (long)PixelFormat.BayerRG8 || pixelFormat == 0x01080009)
                {

                    //先将 Bayer 数据封装为 Halcon 单通道字节图像
                    HOperatorSet.GenImage1(out HObject tempImage, "byte", width, height, dataPtr);
                    //Halcon 去马赛克算子，将 Bayer 图像转换为 RGB 彩色图像
                    //参数1：输入图像 参数2：输出图像 参数3：Bayer 阵列类型（RG 开头，即第一个像素是 R 通道，第二个是 G 通道，按 RGGB 排列）
                    //参数4：插值方式  bilinear-> 线性插值
                    HOperatorSet.CfaToRgb(tempImage, out image, "bayer_rg", "bilinear");
                    tempImage.Dispose();
                }
                // 默认作为Mono8处理
                else
                {
                    HOperatorSet.GenImage1(out image, "byte", width, height, dataPtr);
                }
            }
            finally
            {
                //确保资源释放
                handle.Free();
            }

            return image;
        }

        #endregion

        #region 定时器事件

        /// <summary>
        /// 帧率计算定时器
        /// </summary>
        private void FpsTimer_Tick(object? sender, EventArgs e)
        {
            //Interlocked.Exchange:是 C# System.Threading 命名空间下的 静态原子操作方法
            //对一个变量执行 "读取原始值 → 写入新值" 的组合操作，且这两步是 不可分割的原子操作（中间不会被其他线程插入修改）
            FrameRate = Interlocked.Exchange(ref _frameCountForFps, 0);
        }

        /// <summary>
        /// 统计信息更新定时器
        /// </summary>
        private void StatsUpdateTimer_Tick(object? sender, EventArgs e)
        {
            if (!_hasPendingStats) return;

            _hasPendingStats = false;

            //Interlocked.Read：保证读取过程「不可分割」（不会被其他线程打断）
            //无锁高效：无需手动加 lock，比锁机制更轻量，不阻塞线程，适合高并发场景
            FrameCount = (ulong)Interlocked.Read(ref _pendingFrameCount);
            ImageWidth = Interlocked.Read(ref _pendingImageWidth);
            ImageHeight = Interlocked.Read(ref _pendingImageHeight);
        }

        #endregion


        #region 公开方法

        /// <summary>
        /// 注册图像缓冲区写入方法（由View调用）
        /// </summary>
        public void RegisterImageBufferWriter(Action<HObject> writer)
        {
            _writeImageToBuffer = writer;
        }

        /// <summary>
        /// 注销图像缓冲区写入方法
        /// </summary>
        public void UnregisterImageBufferWriter()
        {
            _writeImageToBuffer = null;
        }

        #endregion


        #region 辅助方法
        /// <summary>
        /// 根据名称查找相机
        /// </summary>
        /// <param name="name">相机名称</param>
        /// <returns>相机实例</returns>
        private ICamera? FindCameraByName(string name)
        {
            foreach (var camera in Cameras)
            {
                if (camera.Config.Name == name)
                    return camera;
            }
            return null;
        }

        /// <summary>
        /// 更新状态信息
        /// </summary>
        private void UpdateStatusText()
        {
            if (SelectedCamera == null)
            {
                StatusText = "未选择相机";
            }
            else if (IsGrabbing)
            {
                StatusText = "采集中";
            }
            else if (IsConnected)
            {
                StatusText = "已连接";
            }
            else
            {
                StatusText = "未连接";
            }
        }

        #endregion

        #region Dispose

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                // 停止定时器
                _fpsTimer.Stop();
                _statsUpdateTimer.Stop();

                // 取消订阅事件
                CameraService.CameraAdded -= OnCameraAdded;
                CameraService.CameraRemoved -= OnCameraRemoved;
                CameraService.GlobalFrameArrived -= OnGlobalFrameArrived;
                CameraService.GlobalErrorOccurred -= OnGlobalErrorOccurred;

                // 清理ROI
                foreach (var roi in RoiList)
                {
                    roi.Dispose();
                }
                RoiList.Clear();

                // 清理图像
                lock (_imageLock)
                {
                    CurrentImage?.Dispose();
                    CurrentImage = null;
                }
            }

            _disposed = true;
        }

        /// <summary>
        /// 析构函数
        /// </summary>
        ~CameraViewModel()
        {
            Dispose(false);
        }

        #endregion
    }
}