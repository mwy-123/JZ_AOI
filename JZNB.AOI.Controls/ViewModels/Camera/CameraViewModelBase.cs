using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.User;
using JZNB.AOI.Controls.Views.Camera;
using JZNB.AOI.Controls.Views.User;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Globals.Light;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.DbModel.Base;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Model.UIInteraction;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Resource.Converters;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Camera.CaliService;
using JZNB.AOI.Service.Dialog;
using JZNB.AOI.Service.Light;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.Service.Turret;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Windows.Themes;
using SqlSugar;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using MessageBox = HandyControl.Controls.MessageBox;

namespace JZNB.AOI.Controls.ViewModels.Camera
{
    public abstract partial class CameraViewModelBase : ViewModelBase
    {
        #region 字段
        public Dispatcher dispatcher;
        public int roiNameCounter = 0;
        #endregion

        #region 图层管理
        /// <summary>
        /// 图层字典
        /// </summary>
        private Dictionary<DisplayLayerType, DisplayLayer> layers;

        /// <summary>
        /// 图层字典
        /// </summary>
        public Dictionary<DisplayLayerType, DisplayLayer> Layers
        {
            get { return layers; }
            set { layers = value; OnPropertyChanged(); }
        }


        private IImageDisplayInterface imageDisplayService;

        /// <summary>
        /// 图像显示接口
        /// </summary>
        public IImageDisplayInterface ImageDisplayService
        {
            get { return imageDisplayService; }
            set { imageDisplayService = value;  OnPropertyChanged(); }
        }



        private ROILayer rOILayers;
        /// <summary>
        /// ROI图层管理
        /// </summary>
        public ROILayer ROILayers
        {
            get { return rOILayers; }
            set { rOILayers = value; OnPropertyChanged(); }
        }

        private HWindow hWindowHandle;

        public HWindow HWindowHandle
        {
            get { return hWindowHandle; }
            set { hWindowHandle = value; OnPropertyChanged(); }
        }

        #endregion

        #region 属性
        /// <summary>
        /// 日志源标识（子类必须实现）
        /// </summary>
        public abstract string LogSource { get; }
        #endregion

        #region 服务

        public ICameraService CameraService { get; }
        public IMotionService MotionService { get; }
        public IHeightMeasureSensorService SensorService { get; }
        public ICaliService? CaliService;
        public ITurretService? TurretService;
        public ILightService? LightService;
        #endregion

        #region 相机相关属性

        [ObservableProperty]
        public ObservableCollection<ICamera> cameras = new();

        private ICamera selectedCamera;
        public ICamera SelectedCamera
        {
            get => selectedCamera;
            set
            {
                // 取消订阅旧相机事件
                if (selectedCamera != null)
                {
                    selectedCamera.FrameArrived -= FrameArrived;
                }

                if (SetProperty(ref selectedCamera, value))
                {
                    // 订阅新相机事件
                    if (selectedCamera != null)
                    {
                        selectedCamera.FrameArrived += FrameArrived;
                    }

                    // 更新镜头列表
                    UpdateLensList();
                    //设置采集按钮状态
                    SetGrabState();
                }
            }
        }

        /// <summary>
        /// 当前选择的光源
        /// </summary>
        [ObservableProperty]
        public RedLightController selectLightTable;

     
        public FrameData currentFrameData;
        public FrameData CurrentFrameData
        {
            get => currentFrameData;
            set
            {
                SetProperty(ref currentFrameData, value);
            }
        }

        [ObservableProperty]
        private bool currentCameraIsConnected;

        [ObservableProperty]
        public ulong frameCount;

        [ObservableProperty]
        public string statusText = "未连接";

        [ObservableProperty]
        public int frameCountForFps;

        [ObservableProperty]
        public bool isBusy;


        private bool isSingleGrabEnabled;
        /// <summary>
        /// 单次采集是否可用
        /// </summary>
        public bool IsSingleGrabEnabled
        {
            get { return isSingleGrabEnabled; }
            set { isSingleGrabEnabled = value; OnPropertyChanged(); }
        }

        private bool isContinuousGrabEnabled;
        /// <summary>
        /// 连续采集是否可用
        /// </summary>
        public bool IsContinuousGrabEnabled
        {
            get { return isContinuousGrabEnabled; }
            set { isContinuousGrabEnabled = value; OnPropertyChanged(); }
        }

        private bool isContinuousStartVisible;
        /// <summary>
        /// 连续采集是否可见
        /// </summary>
        public bool IsContinuousStartVisible
        {
            get { return isContinuousStartVisible; }
            set { isContinuousStartVisible = value; OnPropertyChanged(); }
        }

        private bool isContinuousStopVisible;
        /// <summary>
        /// 停止连续采集是否可见
        /// </summary>
        public bool IsContinuousStopVisible
        {
            get { return isContinuousStopVisible; }
            set { isContinuousStopVisible = value; OnPropertyChanged(); }
        }

        private bool isIOGrabEnabled;
        /// <summary>
        /// IO采集是否可见
        /// </summary>
        public bool IsIOGrabEnabled
        {
            get { return isIOGrabEnabled; }
            set { isIOGrabEnabled = value; OnPropertyChanged(); }
        }

        private bool isIOStartVisible;
        /// <summary>
        /// IO采集是否可见
        /// </summary>
        public bool IsIOStartVisible
        {
            get { return isIOStartVisible; }
            set { isIOStartVisible = value; OnPropertyChanged(); }
        }

        private bool isIOStopVisible;
        /// <summary>
        /// 停止IO采集是否可见
        /// </summary>
        public bool IsIOStopVisible
        {
            get { return isIOStopVisible; }
            set { isIOStopVisible = value; OnPropertyChanged(); }
        }
        #endregion

        #region 镜头相关属性

        /// <summary>
        /// 镜头列表
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<LensConfig> lens = new();

        /// <summary>
        /// 选中的镜头
        /// </summary>
        private LensConfig selectLens;
        public LensConfig SelectLens
        {
            get => selectLens;
            set
            {
                if (SetProperty(ref selectLens, value))
                {
                }
            }
        }

        #endregion

        #region 光源相关属性
        /// <summary>
        /// 是否开启
        /// </summary>
        [ObservableProperty]
        public bool isLightOn;

        /// <summary>
        /// 亮度值
        /// </summary>
        [ObservableProperty]
        public int intensity;

        [ObservableProperty]
        public bool isNormallyOnMode;

        [ObservableProperty]
        public bool isTriggerMode;
        #endregion

        #region 构造函数
        public CameraViewModelBase()
        {
            dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

            // 获取服务
            CameraService = NavService.Services?.GetRequiredService<ICameraService>();
            MotionService = NavService.Services?.GetRequiredService<IMotionService>();
            CaliService = NavService.Services?.GetRequiredService<ICaliService>();
            TurretService = NavService.Services?.GetRequiredService<ITurretService>();
            SensorService = NavService.Services?.GetRequiredService<IHeightMeasureSensorService>();
            LightService = NavService.Services?.GetRequiredService<ILightService>();
            // 初始化相机列表
            if (CameraService != null)
            {
                dispatcher.Invoke(() =>
                {
                    Cameras.Clear();
                    foreach (var camera in CameraService.GetAllCameras())
                    {
                        Cameras.Add(camera);
                    }
                    if (Cameras.Count > 0)
                        SelectedCamera = Cameras[0];
                });
            }

            //RegisterMessages();

        }
        #endregion

        #region 初始化方法
        public virtual void UpdateLensList()
        {
            try
            {
                dispatcher.Invoke(() =>
                {
                    Lens.Clear();

                    if (SelectedCamera is BopixelCamera bopixelCamera)
                    {
                        var turretConfig = bopixelCamera.MFTurret?.TurretConfig;
                        if (turretConfig?.LensList != null)
                        {
                            foreach (var lensConfig in turretConfig.EnabledLensList)
                            {
                                Lens.Add(lensConfig);

                                // 同时更新像素尺寸表格
                                var caliResult = lensConfig.PixelSizeCaliResult;
                            }

                            // 默认选择当前镜头
                            SelectLens = turretConfig.CurrentLens ?? Lens.FirstOrDefault();
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"更新镜头列表失败: {ex.Message}");
            }
        }
        #endregion

        #region ROI名称命名

        public void AssignRoiName(RoiItem roi)
        {
            if (string.IsNullOrEmpty(roi.RoiName))
            {
                string baseName = roi.RoiType switch
                {
                    RoiType.Rectangle => "矩形",
                    RoiType.RotatedRectangle => "旋转矩形",
                    RoiType.Circle => "圆形",
                    RoiType.Ellipse => "椭圆",
                    _ => "ROI"
                };
                roi.RoiName = $"{baseName}_{++roiNameCounter}";
            }

            string originalName = roi.RoiName;
            int suffix = 1;
            while (ROILayers.ListROIs.Any(r => r.RoiName == roi.RoiName))
            {
                roi.RoiName = $"{originalName}_{suffix++}";
            }
        }

        #endregion

        #region 镜头切换命令

        /// <summary>
        /// 镜头选择改变命令
        /// </summary>
        [RelayCommand]
        public async Task LensSelectChangedAsync()
        {
            if (SelectLens == null) return;

            try
            {
                IsBusy = true;
                string magText = SelectLens.Magnification.GetDescription();

                // PS: 实际切换镜头的逻辑（调用转塔服务）
                // 需要先判断Z轴位置是否安全
                await Task.Run(() =>
                {
                    SelectedCamera?.MFTurret?.MoveDesignateLens(SelectLens!.Magnification);
                });

                LogService.Instance.Info($"切换到镜头: {magText}", LogSource);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"切换镜头失败: {ex.Message}", LogSource);
                MessageBox.Show($"切换镜头失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 相机选择变更命令
        /// </summary>
        [RelayCommand]
        public async Task CameraSelectionChanged(RoutedPropertyChangedEventArgs<ICamera>? args)
        {
            if (SelectedCamera == null) return;

            try
            {
                IsBusy = true;
                await Task.Run(() =>
                {
                    UpdateStatusText();
                    SetGrabState();
                    if (args?.NewValue != null)
                    {
                        LogService.Instance.Info($"相机切换到: {args.NewValue.Config.Name}", LogSource);
                    }
                });
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"切换相机失败: {ex.Message}", LogSource);
            }
            finally
            {
                IsBusy = false;
            }
        }
        #endregion

        #region 相机和图像命令

        [RelayCommand]
        public void ApplyExposure()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected) return;

            if (SelectedCamera is BopixelCamera bopixelCamera)
            {
                if (!bopixelCamera.SetExposureTime(SelectedCamera.Config.ExposureTime))
                {
                    MessageBox.Show("设置曝光时间失败", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                    LogService.Instance.Error($"设置曝光时间失败: {SelectedCamera.Config.ExposureTime}", LogSource);
                }
            }
        }

        [RelayCommand]
        public void ApplyGain()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected) return;

            if (SelectedCamera is BopixelCamera bopixelCamera)
            {
                if (!bopixelCamera.SetGain(SelectedCamera.Config.Gain))
                {
                    MessageBox.Show("设置增益失败", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                    LogService.Instance.Error($"设置增益失败: {SelectedCamera.Config.Gain}", LogSource);
                }
            }
        }

        [RelayCommand]
        public async Task RefreshCamerasAsync()
        {
            if (IsBusy) return;

            try
            {
                IsBusy = true;

                await dispatcher.InvokeAsync(() =>
                {
                    Cameras.Clear();
                    if (CameraService != null)
                    {
                        foreach (var camera in CameraService.GetAllCameras())
                        {
                            Cameras.Add(camera);
                        }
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
        /// 连接相机
        /// </summary>
        [RelayCommand]
        public async Task ConnectAsync()
        {
            if (SelectedCamera == null || IsBusy) return;

            try
            {
                IsBusy = true;
                bool result = await Task.Run(() => SelectedCamera.Connect());

                if (!result)
                {
                    MessageBox.Show("相机连接失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                SetGrabState();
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
        public async Task DisconnectAsync()
        {
            if (SelectedCamera == null || IsBusy) return;

            try
            {
                IsBusy = true;
                bool result = await Task.Run(() => SelectedCamera.Disconnect());

                if (result)
                {
                    LogService.Instance.Info($"{SelectedCamera.Config.Name} 关闭成功", LogSource);
                }
                SetGrabState();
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
            if (SelectedCamera == null || !SelectedCamera.IsGrabbing) return;
            SelectedCamera.TriggerOnce();
        }




        /// <summary>
        /// 执行单次采集命令
        /// </summary>
        [RelayCommand]
        public async Task SingleGrab()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected)
            {
                return;
            }

            try
            {
                IsBusy = true;
                SelectedCamera.Config.CollectMode = CollectMode.Software;

                switch (SelectedCamera)
                {
                    case BopixelCamera bopixelCamera:
                        if (bopixelCamera.ConfigureSoftwareTriggerMode(framePeriodUs: SelectedCamera
                            .Config.DeviceFramePeriod, exposurePulseUs: SelectedCamera.Config.ExposureTime))
                        {
                            SelectedCamera.Config.TriggerMode = TriggerMode.On;
                            SelectedCamera.Config.TriggerSource = TriggerSource.Software;
                        }
                        break;
                }

                bool result = await Task.Run(() => SelectedCamera.StartGrabbing());
                if (!result)
                {
                    MessageBox.Show("启动采集失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }

                SelectedCamera.TriggerOnce();

                // 等待一小段时间让图像到达
                await Task.Delay(20);

                // 停止采集
                await Task.Run(() => SelectedCamera.StopGrabbing());

                SelectedCamera.Config.CollectMode = CollectMode.None;

                //  更新状态
                SetGrabState();
            }
            catch (Exception ex)
            {
                SelectedCamera.Config.CollectMode = CollectMode.None;
                LogService.Instance.Error($"单次采集失败: {ex.Message}", LogSource);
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
        public async Task StopGrabAsync()
        {
            if (SelectedCamera == null || IsBusy) return;

            try
            {
                IsBusy = true;
                bool result = await Task.Run(() => SelectedCamera.StopGrabbing());

                string isstop = result ? "成功" : "失败";
                LogService.Instance.Info($"{SelectedCamera.Config.Name} 停止采集 {isstop}", LogSource);
                SetGrabState();
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 执行实时采集开始命令
        /// </summary>
        [RelayCommand]
        public async Task ContinuousGrab()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected)
            {
                return;
            }

            try
            {
                SelectedCamera.Config.CollectMode = CollectMode.FreeRun;

                // 设置自由运行模式
                switch (SelectedCamera)
                {
                    case BopixelCamera bopixelCamera:
                        if (bopixelCamera.ConfigureFreeRunMode())
                        {
                            bopixelCamera.Config.TriggerSource = TriggerSource.LinkTrigger0;
                        }
                        break;
                }

                bool result = await Task.Run(() => SelectedCamera.StartGrabbing());
                SetGrabState();
                if (!result)
                {
                    MessageBox.Show("启动采集失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                SelectedCamera.Config.CollectMode = CollectMode.None;

                LogService.Instance.Error($"实时采集失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 执行实时采集停止命令
        /// </summary>
        [RelayCommand]
        public async Task StopContinuousGrab()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected)
            {
                return;
            }

            try
            {
                // 停止采集
                bool result = await Task.Run(() => SelectedCamera.StopGrabbing());

                if (!result)
                {
                    MessageBox.Show("停止采集失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                SelectedCamera.Config.CollectMode = CollectMode.None;
                SetGrabState();
            }
            catch (Exception ex)
            {
                SelectedCamera.Config.CollectMode = CollectMode.None;
                LogService.Instance.Error($"停止采集失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 执行IO采集开始命令
        /// </summary>
        [RelayCommand]
        public async Task IOGrab()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected)
            {
                return;
            }

            try
            {
                SelectedCamera.Config.CollectMode = CollectMode.Hardware;

                switch (SelectedCamera)
                {
                    case BopixelCamera bopixelCamera:
                        if (bopixelCamera.ConfigureCameraIoHardwareTriggerMode("Line0"))
                        {
                            SelectedCamera.Config.TriggerMode = TriggerMode.On;
                            SelectedCamera.Config.TriggerSource = TriggerSource.Line1;
                        }
                        break;
                }

                bool result = await Task.Run(() => SelectedCamera.StartGrabbing());
                SetGrabState();
                if (!result)
                {
                    MessageBox.Show("启动采集失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                SelectedCamera.Config.CollectMode = CollectMode.None;
                LogService.Instance.Error($"IO采集失败: {ex.Message}", LogSource);
            }
        }



        #endregion

        #region 图像交互工具栏命令
        /// <summary>
        /// 保存图片
        /// </summary>
        [RelayCommand]
        public void SaveImage()
        {
            if (CurrentFrameData == null) return;

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "BMP图像|*.bmp|PNG图像|*.png|JPEG图像|*.jpg|TIFF图像|*.tiff|所有文件|*.*",
                DefaultExt = ".bmp",
                FileName = $"Image_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    string ext = Path.GetExtension(dialog.FileName).ToLower();
                    string format = ext switch
                    {
                        ".png" => "png",
                        ".jpg" or ".jpeg" => "jpeg",
                        ".tiff" or ".tif" => "tiff",
                        _ => "bmp"
                    };

                    using HObject currimage = CurrentFrameData.ToHObject();
                    HOperatorSet.WriteImage(currimage, format, 0, dialog.FileName);
                    LogService.Instance.Info($"图像已保存到: {dialog.FileName}", LogSource);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"保存图像失败: {ex.Message}", LogSource);
                    MessageBox.Show($"保存图像失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// 加载图片
        /// </summary>
        [RelayCommand]
        public void LoadImage()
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

                    CurrentFrameData = FrameData.FromHObject(image);
                    //CurrentFrameData = FrameData.FromHObject(image);
                    HOperatorSet.GetImageSize(image, out HTuple width, out HTuple height);
                    if (SelectedCamera != null)
                    {
                        SelectedCamera.Config.Width = width.I;
                        SelectedCamera.Config.Height = height.I;
                    }

                    image.Dispose();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载图像失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }
        /// <summary>
        /// 绘制矩形
        /// </summary>
        [RelayCommand]
        public void DrawRectangle()
        {
            ImageDisplayService?.DrawRectangle();
        }

        public RoiItem CreateRectangleROI()
        {
            return ImageDisplayService.DrawRectangle();
        }
        public RoiItem CreateRectangleROI(string name)
        {
            return ImageDisplayService.DrawRectangle(name);
        }

        /// <summary>
        /// 绘制旋转矩形
        /// </summary>
        [RelayCommand]
        public void DrawRotatedRectangle()
        {
            ImageDisplayService?.DrawRectangle2();
        }

        /// <summary>
        /// 绘制旋转矩形
        /// </summary>
        public RoiItem DrawRotatedRectangle(string name)
        {
            return ImageDisplayService?.DrawRectangle2(name);
        }

        /// <summary>
        /// 绘制圆形
        /// </summary>
        [RelayCommand]
        public void DrawCircle()
        {
            ImageDisplayService.DrawCircle();
        }


        /// <summary>
        /// 绘制椭圆
        /// </summary>
        [RelayCommand]
        public void DrawEllipse()
        {
            ImageDisplayService.DrawEllipse();
        }

        /// <summary>
        /// 橡皮擦工具
        /// </summary>
        [RelayCommand]
        public void EraserTool()
        {
            if (CurrentFrameData == null) return;
            if (ROILayers.SelectedROI == null) return;


            var dlg = NavService.Services!.GetRequiredService<IDialogService>();
            EraserToolInfo eraserToolInfo = new EraserToolInfo(CurrentFrameData.ToHObject(),ROILayers.SelectedROI);

            dlg.ShowCustomDialog<EraserToolWindow, EraserToolWindowViewModel>(eraserToolInfo, false,(buttonResult, parameter) =>
            {
                ManualMoveRoi(buttonResult, parameter);
            });
        }

        /// <summary>
        /// 十字标记
        /// </summary>
        [RelayCommand]
        public void Crosshair()
        {
            ImageDisplayService.ToggleCrosshair();
        }

        /// <summary>
        /// 网格线标记
        /// </summary>
        [RelayCommand]
        public void GridLines()
        {
            ImageDisplayService.ToggleGrid();
        }

        /// <summary>
        /// 自适应窗口
        /// </summary>
        [RelayCommand]
        public void FitToWindow()
        {
            ImageDisplayService.FitToWindow();
        }

        /// <summary>
        /// 1：1显示
        /// </summary>
        [RelayCommand]
        public void Zoom1To1()
        {
            ImageDisplayService.Zoom1To1();
        }
        #endregion

        #region ROI 操作命令

        [RelayCommand]
        public void ShowSelectedRoi()
        {
            if (ROILayers.SelectedROI != null)
            {
                ROILayers.SelectedROI.IsVisible = true;
                ROILayers.MarkDirty();
                ImageDisplayService.RequestRender(false);
            }
        }

        [RelayCommand]
        public void ShowAllRoi()
        {
            foreach (var roi in ROILayers.ListROIs) roi.IsVisible = true;
            ROILayers.MarkDirty();
            ImageDisplayService.RequestRender(false);
        }

        [RelayCommand]
        public void HideSelectedRoi()
        {
            if (ROILayers.SelectedROI != null)
            {
                ROILayers.SelectedROI.IsVisible = false;
                ROILayers.MarkDirty();
                ImageDisplayService.RequestRender(false);
            }

        }

        [RelayCommand]
        public void HideAllRoi()
        {
            foreach (var roi in ROILayers.ListROIs) roi.IsVisible = false;
            ROILayers.MarkDirty();
            ImageDisplayService.RequestRender(false);
        }

        [RelayCommand]
        public void ToggleSelectedRoiVisibility()
        {
            if (ROILayers.SelectedROI != null) { ROILayers.SelectedROI.IsVisible = !ROILayers.SelectedROI.IsVisible; }
            ImageDisplayService.RequestRender(false);
        }

        [RelayCommand]
        public void DeleteSelectedRoi()
        {
            if (ROILayers.SelectedROI == null) return;
            if (MessageBox.Show($"确定要删除 '{ROILayers.SelectedROI.RoiName}' 吗？", "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                var roiToDelete = ROILayers.SelectedROI;
                ROILayers.ListROIs.Remove(roiToDelete);
                roiToDelete.Dispose();
                ROILayers.SelectedROI = ROILayers.ListROIs.FirstOrDefault();
                ImageDisplayService.RequestRender(false);
            }
        }



        [RelayCommand]
        public void ClearAllRoi()
        {
            if (ROILayers.ListROIs.Count == 0) return;
            if (MessageBox.Show($"确定要删除所有 {ROILayers.ListROIs.Count} 个ROI吗？", "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                foreach (var roi in ROILayers.ListROIs) roi.Dispose();
                ROILayers.ListROIs.Clear();
                ROILayers.SelectedROI = null;
                roiNameCounter = 0;
                ImageDisplayService.RequestRender(false);
            }
        }

        [RelayCommand]
        public void DuplicateSelectedRoi()
        {
            if (ROILayers.SelectedROI == null) return;
            var clonedRoi = ROILayers.SelectedROI.Clone();
            AssignRoiName(clonedRoi);
            ROILayers.ListROIs.Add(clonedRoi);
            ROILayers.SelectedROI = clonedRoi;
            ImageDisplayService.RequestRender(false);
        }

        [RelayCommand]
        public void MoveRoiToTop()
        {
            if (ROILayers.SelectedROI == null || ROILayers.ListROIs.Count <= 1) return;
            var roi = ROILayers.SelectedROI;
            ROILayers.ListROIs.Remove(roi);
            ROILayers.ListROIs.Add(roi);
            ROILayers.SelectedROI = roi;
        }

        [RelayCommand]
        public void MoveRoiToBottom()
        {
            if (ROILayers.SelectedROI == null || ROILayers.ListROIs.Count <= 1) return;
            var roi = ROILayers.SelectedROI;
            ROILayers.ListROIs.Remove(roi);
            ROILayers.ListROIs.Insert(0, roi);
            ROILayers.SelectedROI = roi;
        }


        public void ManualMoveRoi(ButtonResult dialogResult, object param)
        {
            if (param is EraserToolInfo eraserToolInfo)
            {
                RoiItem roiItem =  ROILayers?.ListROIs?.Where(s => s.RoiName == eraserToolInfo.Roiitem.RoiName).FirstOrDefault();
                roiItem?.UpdateRoi( eraserToolInfo.Roiitem);
                ImageDisplayService.ManualMoveRoi();
            }
        }
        #endregion

        #region ROI 文件操作命令

        /// <summary>
        /// 保存ROI到文件
        /// </summary>
        [RelayCommand]
        public void SaveRoi()
        {
            if (ROILayers.ListROIs.Count == 0)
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
                    MessageBox.Show($"成功保存 {ROILayers.ListROIs.Count} 个ROI", "保存成功", MessageBoxButton.OK, MessageBoxImage.Information);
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
        public void LoadRoi()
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
        public void SaveRoiToFile(string filePath)
        {
            string? baseDir = Path.GetDirectoryName(filePath);

            using var writer = new StreamWriter(filePath);
            writer.WriteLine($"# ROI File - Created: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            writer.WriteLine($"ROI_COUNT:{ROILayers.ListROIs.Count}");
            writer.WriteLine();

            foreach (var roi in ROILayers.ListROIs)
            {
                writer.WriteLine($"[ROI]");
                writer.WriteLine($"TYPE:{roi.RoiType}");
                writer.WriteLine($"NAME:{roi.RoiName}");
                writer.WriteLine($"COLOR:{roi.DrawColor}");
                writer.WriteLine($"VISIBLE:{roi.IsVisible}");

                switch (roi.RoiType)
                {
                    case RoiType.Rectangle:
                        //writer.WriteLine($"X:{roi.X:F6}");
                        //writer.WriteLine($"Y:{roi.Y:F6}");
                        //writer.WriteLine($"Width:{roi.Width:F6}");
                        //writer.WriteLine($"Height:{roi.Height:F6}");
                        break;

                    case RoiType.RotatedRectangle:
                        //writer.WriteLine($"ROW:{roi.Row:F6}");
                        //writer.WriteLine($"COL:{roi.Col:F6}");
                        //writer.WriteLine($"PHI:{roi.Phi:F6}");
                        //writer.WriteLine($"LENGTH1:{roi.Length1:F6}");
                        //writer.WriteLine($"LENGTH2:{roi.Length2:F6}");
                        break;

                    case RoiType.Circle:
                        //writer.WriteLine($"ROW:{roi.Row:F6}");
                        //writer.WriteLine($"COL:{roi.Col:F6}");
                        //writer.WriteLine($"RADIUS:{roi.Radius:F6}");
                        break;

                    case RoiType.Ellipse:
                        //writer.WriteLine($"ROW:{roi.Row:F6}");
                        //writer.WriteLine($"COL:{roi.Col:F6}");
                        //writer.WriteLine($"PHI:{roi.Phi:F6}");
                        //writer.WriteLine($"RADIUS1:{roi.Radius1:F6}");
                        //writer.WriteLine($"RADIUS2:{roi.Radius2:F6}");
                        break;
                }

                writer.WriteLine($"[/ROI]");
                writer.WriteLine();
            }
        }

        /// <summary>
        /// 从文件加载ROI
        /// </summary>
        public int LoadRoiFromFile(string filePath)
        {
            //// 询问是否清除现有ROI
            //if (ROILayers.ListROIs.Count > 0)
            //{
            //    var result = MessageBox.Show("是否清除现有的ROI后再加载？\n\n是 - 清除后加载\n否 - 追加到现有列表",
            //        "加载选项", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);

            //    if (result == MessageBoxResult.Cancel) return 0;

            //    if (result == MessageBoxResult.Yes)
            //    {
            //        foreach (var roi in ROILayers.ListROIs)
            //        {
            //            roi.Dispose();
            //        }
            //        ROILayers.ListROIs.Clear();
            //        roiNameCounter = 0;
            //    }
            //}

            //int loadedCount = 0;
            //string? baseDir = Path.GetDirectoryName(filePath);

            //using var reader = new StreamReader(filePath);
            //string? line;
            //ROICircle? currentRoi = null;
            //bool inRoiBlock = false;

            //while ((line = reader.ReadLine()) != null)
            //{
            //    line = line.Trim();
            //    if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

            //    if (line == "[ROI]")
            //    {
            //        currentRoi = new ROICircle();
            //        inRoiBlock = true;
            //        continue;
            //    }

            //    if (line == "[/ROI]" && currentRoi != null)
            //    {
            //        bool success = false;

            //        success = currentRoi.RebuildRegion();

            //        if (success)
            //        {
            //            // 确保名称唯一
            //            string baseName = currentRoi.Name;
            //            int suffix = 1;
            //            while (ROILayers.ListROIs.Any(r => r.RoiName == currentRoi.Name))
            //            {
            //                currentRoi.Name = $"{baseName}_{suffix++}";
            //            }

            //            ROILayers.ListROIs.Add(currentRoi);
            //            loadedCount++;
            //        }
            //        else
            //        {
            //            currentRoi.Dispose();
            //        }

            //        currentRoi = null;
            //        inRoiBlock = false;
            //        continue;
            //    }

            //    if (!inRoiBlock || currentRoi == null) continue;

            //    // 解析属性
            //    int colonIndex = line.IndexOf(':');
            //    if (colonIndex <= 0) continue;

            //    string key = line.Substring(0, colonIndex).Trim();
            //    string value = line.Substring(colonIndex + 1).Trim();

            //    try
            //    {
            //        switch (key)
            //        {
            //            case "TYPE":
            //                currentRoi.Roitype = Enum.Parse<RoiType>(value);
            //                break;
            //            case "NAME":
            //                currentRoi.Name = value;
            //                break;
            //            case "COLOR":
            //                currentRoi.Color = value;
            //                break;
            //            case "VISIBLE":
            //                currentRoi.IsVisible = bool.Parse(value);
            //                break;
            //            case "LINEWIDTH":
            //                currentRoi.LineWidth = int.Parse(value);
            //                break;
            //            case "DESCRIPTION":
            //                currentRoi.Description = value;
            //                break;
            //            case "ROW1":
            //                currentRoi.X = int.Parse(value);
            //                break;
            //            case "COL1":
            //                currentRoi.Y = int.Parse(value);
            //                break;
            //            case "ROW2":
            //                currentRoi.Width = int.Parse(value);
            //                break;
            //            case "COL2":
            //                currentRoi.Height = int.Parse(value);
            //                break;
            //            case "ROW":
            //                currentRoi.Row = double.Parse(value);
            //                break;
            //            case "COL":
            //                currentRoi.Col = double.Parse(value);
            //                break;
            //            case "PHI":
            //                currentRoi.Phi = double.Parse(value);
            //                break;
            //            case "LENGTH1":
            //                currentRoi.Length1 = double.Parse(value);
            //                break;
            //            case "LENGTH2":
            //                currentRoi.Length2 = double.Parse(value);
            //                break;
            //            case "RADIUS":
            //                currentRoi.Radius = double.Parse(value);
            //                break;
            //            case "RADIUS1":
            //                currentRoi.Radius1 = double.Parse(value);
            //                break;
            //            case "RADIUS2":
            //                currentRoi.Radius2 = double.Parse(value);
            //                break;
            //            case "ROWS":
            //                currentRoi.Rows = value.Split(',').Select(double.Parse).ToArray();
            //                break;
            //            case "COLS":
            //                currentRoi.Cols = value.Split(',').Select(double.Parse).ToArray();
            //                break;
            //            case "REGION_FILE":
            //                if (!string.IsNullOrEmpty(baseDir))
            //                {
            //                    string regionPath = Path.Combine(baseDir, value);
            //                    if (File.Exists(regionPath))
            //                    {
            //                        HOperatorSet.ReadRegion(out HObject region, regionPath);
            //                        currentRoi.Region = region;
            //                    }
            //                }
            //                break;
            //        }
            //    }
            //    catch (Exception ex)
            //    {
            //        LogService.Instance.Warn($"解析ROI属性失败: {key}={value}, 错误: {ex.Message}", LogSource);
            //    }
            //}

            return 1;
        }

        #endregion

        [RelayCommand]
        public void SetLightValue()
        {
            SelectedCamera.LightControl?.SetIntensity(SelectedCamera.LightControl.LightControlInfo.Intensity);
        }


        #region 事件处理

        public void FrameArrived(object? sender, FrameData e)
        {
            CurrentFrameData = e;
        }

        /// <summary>
        /// 设置采集状态 - 统一管理所有采集按钮的启用和可见状态
        /// </summary>
        public void SetGrabState()
        {
            // 情况1: 相机未选择或未连接 - 所有按钮禁用，显示开始按钮
            if (SelectedCamera == null || !SelectedCamera.IsConnected)
            {
                // 禁用所有采集按钮
                IsSingleGrabEnabled = false;
                IsContinuousGrabEnabled = false;
                IsIOGrabEnabled = false;

                // 显示开始按钮，隐藏停止按钮
                IsContinuousStartVisible = true;
                IsContinuousStopVisible = false;
                IsIOStartVisible = true;
                IsIOStopVisible = false;
                return;
            }

            // 情况2: 已连接但未采集 - 所有开始按钮可用
            if (!SelectedCamera.IsGrabbing)
            {
                IsSingleGrabEnabled = true;
                IsContinuousGrabEnabled = true;
                IsIOGrabEnabled = true;

                IsContinuousStartVisible = true;
                IsContinuousStopVisible = false;
                IsIOStartVisible = true;
                IsIOStopVisible = false;
                return;
            }

            // 情况3: 正在采集 - 根据触发源决定显示哪个停止按钮
            // 禁用所有开始按钮
            IsSingleGrabEnabled = false;
            IsContinuousGrabEnabled = false;
            IsIOGrabEnabled = false;

            var triggerSource = SelectedCamera.Config.TriggerSource;

            // 判断是实时采集（自由运行/软触发）还是IO采集
            bool isIOTrigger = triggerSource == TriggerSource.Line0 ||
                               triggerSource == TriggerSource.Line1;

            if (isIOTrigger)
            {
                // IO采集中 - 显示IO停止按钮
                IsContinuousStartVisible = true;
                IsContinuousStopVisible = false;
                IsIOStartVisible = false;
                IsIOStopVisible = true;
            }
            else
            {
                // 实时采集中（LinkTrigger0, Software等）- 显示实时停止按钮
                IsContinuousStartVisible = false;
                IsContinuousStopVisible = true;
                IsIOStartVisible = true;
                IsIOStopVisible = false;
            }
        }


        /// <summary>
        /// 更新状态信息
        /// </summary>
        public void UpdateStatusText()
        {
            if (SelectedCamera == null)
            {
                CurrentCameraIsConnected = false;

                StatusText = "未选择相机";
            }
            else if (SelectedCamera.IsGrabbing)
            {
                StatusText = "采集中";
            }
            else if (SelectedCamera.IsConnected)
            {
                CurrentCameraIsConnected = true;
                StatusText = "已连接";
            }
            else
            {
                CurrentCameraIsConnected = false;
                StatusText = "未连接";
            }
        }
        #endregion
    }
}
