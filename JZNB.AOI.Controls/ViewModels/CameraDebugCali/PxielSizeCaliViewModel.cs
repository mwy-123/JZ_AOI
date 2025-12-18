using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Emgu.CV.Aruco;
using HalconDotNet;
using HandyControl.Controls;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Motion;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.NinePointCali;
using JZNB.AOI.Model.Camera.RotationCenterCali;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Resource.Converters;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Camera.CaliService;
using JZNB.AOI.Service.Motion;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using MessageBox = HandyControl.Controls.MessageBox;

namespace JZNB.AOI.Controls.ViewModels.CameraDebugCali
{
    public partial class PxielSizeCaliViewModel : ViewModelBase
    {

        private int selectRow;

        public int SelectRow
        {
            get { return selectRow; }
            set { selectRow = value; OnPropertyChanged(); }
        }


        private int selectCol;

        public int SelectCol
        {
            get { return selectCol; }
            set { selectCol = value; OnPropertyChanged(); }
        }

        [ObservableProperty]
        private ObservableCollection<string> selectDiePos = new ObservableCollection<string>
        {
            "左上角",
            "右下角"
        };

        [ObservableProperty]
        private string currentDiePos;

        [RelayCommand]
        public void TestSaveImage()
        {
            if (CurrentFrameData == null)
            {
                LogService.Instance.Error("当前图片数据为空", LogSource);
                return;
            }

            if (SelectRow == null || SelectCol == null || string.IsNullOrEmpty(CurrentDiePos))
            {
                LogService.Instance.Error("选择数据为空", LogSource);
                return;
            }

            var bmp = CurrentFrameData.ToBitmap();
            if (!Directory.Exists(Commons.AcquireImagesDir))
            {
                Directory.CreateDirectory(Commons.AcquireImagesDir);
            }
            

            var posx = MotionService!.AxisX!.GetPosition();
            var posy = MotionService!.AxisY!.GetPosition();

            var filePath = Path.Combine(Commons.AcquireImagesDir, $"dieRow_{SelectRow}_dieCol_{SelectCol}_stageX_{posx}_stageY_{posy}{CurrentDiePos}.bmp");
            bmp.Save(filePath, ImageFormat.Bmp);

        }


        #region 字段

        private readonly Dispatcher dispatcher;
        private int roiNameCounter = 0;
        public string LogSource => "PixelSizeCaliViewModel";

        /// <summary>
        /// 标定任务
        /// </summary>
        private Task? calibrationTask = null;

        /// <summary>
        /// 标定取消令牌
        /// </summary>
        private CancellationTokenSource? calibrationCts = null;

        #endregion

        #region 服务

        private readonly ICameraService? CameraService;
        private readonly IMotionService? MotionService;
        private readonly ICaliService? CaliService;

        #endregion

        #region 相机相关属性

        [ObservableProperty]
        private ObservableCollection<ICamera> cameras = new();

        private ICamera? selectedCamera;
        public ICamera? SelectedCamera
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

                    if (SelectedCamera != null)
                    {
                        // ✅ 更新采集按钮状态
                        bool res = SelectedCamera!.Adapter.SetString("ReverseX", "true", ParameterLevel.Camera);
                        res = SelectedCamera!.Adapter.SetString("ReverseY", "true", ParameterLevel.Camera);
                    }

                    SetGrabState();
                }
            }
        }

        [ObservableProperty]
        private FrameData? currentFrameData;

        [ObservableProperty]
        private ulong frameCount;

        [ObservableProperty]
        private int frameCountForFps;

        [ObservableProperty]
        private bool isBusy;

        #endregion

        #region 镜头相关属性

        /// <summary>
        /// 镜头列表
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<LensConfig> lens = new();

        /// <summary>
        /// 选中的镜头
        /// </summary>
        private LensConfig? selectLens;
        public LensConfig? SelectLens
        {
            get => selectLens;
            set
            {
                if (SetProperty(ref selectLens, value))
                {
                    UpdateCurrentLensInfo();
                }
            }
        }

        #endregion

        #region ROI相关属性

        [ObservableProperty]
        private RoiType currentRoiType = RoiType.None;

        [ObservableProperty]
        private ObservableCollection<RoiItem> roiList = new();

        [ObservableProperty]
        private RoiItem? selectedRoi;

        [ObservableProperty]
        private bool isDrawingRoi;

        [ObservableProperty]
        private string templateSavePath = "";

        #endregion

        #region 光源相关属性
        /// <summary>
        /// 是否开启
        /// </summary>
        [ObservableProperty]
        private bool isLightOn;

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
        #endregion


        #region 标定相关属性

        /// <summary>
        /// 标定模式数据
        /// </summary>
        [ObservableProperty]
        private CaliMode caliMode = new();

        /// <summary>
        /// 计算得到的像元尺寸X (mm/pixel)
        /// </summary>
        [ObservableProperty]
        private double pixelSizeX;

        /// <summary>
        /// 计算得到的像元尺寸Y (mm/pixel)
        /// </summary>
        [ObservableProperty]
        private double pixelSizeY;

        /// <summary>
        /// RMS误差
        /// </summary>
        [ObservableProperty]
        private double rmsError;

        /// <summary>
        /// 旋转角度 (度)
        /// </summary>
        [ObservableProperty]
        private double rotationDeg;

        /// <summary>
        /// 模板显示区域
        /// </summary>
        [ObservableProperty]
        private HObject? patternRegion;

        /// <summary>
        /// 移动步距 (mm)
        /// </summary>
        [ObservableProperty]
        private double moveDistance = 0.5;

        /// <summary>
        /// 当前标定点索引
        /// </summary>
        [ObservableProperty]
        private int currentPointIndex;

        /// <summary>
        /// 总标定点数
        /// </summary>
        [ObservableProperty]
        private int totalPoints = 9;

        /// <summary>
        /// 标定状态信息
        /// </summary>
        [ObservableProperty]
        private string calibrationStatus = "就绪";

        /// <summary>
        /// 是否正在标定
        /// </summary>
        [ObservableProperty]
        private bool isCalibrating;

        /// <summary>
        /// 稳定等待时间 (ms)
        /// </summary>
        [ObservableProperty]
        private int stabilizationDelay = 200;

        /// <summary>
        /// 2D像素尺寸数据集合 (用于DataGrid显示)
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<PixelSize2DData> pixelSize2DCollection = new();

        /// <summary>
        /// 手动输入的像素尺寸值
        /// </summary>
        [ObservableProperty]
        private double manualPixelSizeInput;

        #endregion

        #region 构造函数

        public PxielSizeCaliViewModel()
        {
            dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

            // 获取服务
            CameraService = NavService.Services?.GetRequiredService<ICameraService>();
            MotionService = NavService.Services?.GetRequiredService<IMotionService>();
            CaliService = NavService.Services?.GetRequiredService<ICaliService>();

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

            RegisterMessages();
        }

        #endregion

        #region 初始化方法

        /// <summary>
        /// 更新镜头列表（从当前选中相机的转塔获取）
        /// </summary>
        private void UpdateLensList()
        {
            try
            {
                dispatcher.Invoke(() =>
                {
                    Lens.Clear();
                    PixelSize2DCollection.Clear();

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
                                LoadPixelSizeDataGrid(lensConfig);
                            }

                            // 默认选择当前镜头
                            SelectLens = turretConfig.CurrentLens ?? Lens.FirstOrDefault();
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"更新镜头列表失败: {ex.Message}", LogSource);
            }
        }

        private void LoadPixelSizeDataGrid(LensConfig lensConfig)
        {
            PixelSize2DCollection.Add(new PixelSize2DData
            {
                MagnificationEnum = lensConfig.Magnification,
                PixelSizeX = lensConfig.PixelSizeCaliResult?.PixelSizeX ?? 0,
                PixelSizeY = lensConfig.PixelSizeCaliResult?.PixelSizeY ?? 0,
                IsCalibrated = lensConfig.PixelSizeCaliResult?.Success ?? false,
                RmsError = lensConfig.PixelSizeCaliResult?.RmsError ?? 0
            });
        }

        /// <summary>
        /// 更新当前镜头信息显示
        /// </summary>
        private void UpdateCurrentLensInfo()
        {
            try
            {
                if (SelectLens?.PixelSizeCaliResult != null)
                {
                    var result = SelectLens.PixelSizeCaliResult;
                    PixelSizeX = result.PixelSizeX;
                    PixelSizeY = result.PixelSizeY;
                    RotationDeg = result.RotationDeg;
                    RmsError = result.RmsError;
                }
                else
                {
                    PixelSizeX = 0;
                    PixelSizeY = 0;
                    RotationDeg = 0;
                    RmsError = 0;
                }

                CalibrationStatus = SelectLens != null
                    ? $"当前镜头: {SelectLens.Magnification.GetDescription()}"
                    : "未选择镜头";
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"更新镜头信息失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 刷新像素尺寸表格显示
        /// </summary>
        private void RefreshPixelSizeTable()
        {
            dispatcher.Invoke(() =>
            {
                PixelSize2DCollection.Clear();

                if (SelectedCamera is BopixelCamera bopixelCamera)
                {
                    var turretConfig = bopixelCamera.MFTurret?.TurretConfig;
                    if (turretConfig?.LensList != null)
                    {
                        foreach (var lensConfig in turretConfig.EnabledLensList)
                        {
                            LoadPixelSizeDataGrid(lensConfig);
                        }
                    }
                }
            });
        }

        #endregion

        #region 镜头切换命令

        /// <summary>
        /// 镜头选择改变命令
        /// </summary>
        [RelayCommand]
        private async Task LensSelectChangedAsync()
        {
            if (SelectLens == null) return;

            try
            {
                IsBusy = true;
                string magText = SelectLens.Magnification.GetDescription();
                CalibrationStatus = $"正在切换到 {magText} 镜头...";

                // PS: 实际切换镜头的逻辑（调用转塔服务）
                // 需要先判断Z轴位置是否安全
                // await TurretService.SwitchLensAsync(SelectLens);

                await Task.Delay(100); // 模拟切换延时

                // 更新显示
                UpdateCurrentLensInfo();

                CalibrationStatus = $"已切换到 {magText} 镜头";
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
        /// 切换相机改变命令
        /// </summary>
        /// <returns></returns>
        [RelayCommand]
        private async Task CameraSelectionChanged()
        {
            if (SelectedCamera == null) return;

            try
            {
                IsBusy = true;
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

        #region 标定核心命令

        /// <summary>
        /// 创建模板命令
        /// </summary>
        [RelayCommand]
        private void CreatePattern()
        {
            try
            {
                if (CurrentFrameData == null)
                {
                    MessageBox.Show("请先获取图像", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (SelectedRoi == null || SelectedRoi.Region == null)
                {
                    MessageBox.Show("请先绘制ROI区域作为模板区域", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (CaliService == null)
                {
                    MessageBox.Show("标定服务未初始化", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                IsBusy = true;
                CalibrationStatus = "正在创建模板...";

                // 获取当前图像
                using HObject image = CurrentFrameData.ToHObject();

                // 使用选中的ROI作为模板区域
                HObject region = SelectedRoi.Region.Clone();

                // 创建形状模板
                bool success = CaliService.CreateShapeModel(image, region, CaliMode);

                if (success)
                {
                    CalibrationStatus = "模板创建成功";
                    PatternRegion = region.Clone();

                    MessageBox.Show(
                        "模板创建成功！\n\n" +
                        $"模板中心: ({CaliMode.PatternCenterRow:F2}, {CaliMode.PatternCenterCol:F2})\n\n" +
                        "现在可以点击\"校准\"按钮开始N点标定。",
                        "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    CalibrationStatus = "模板创建失败";
                    MessageBox.Show("模板创建失败，请检查ROI区域是否包含足够的特征",
                        "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                GetPiexToMachine(CurrentFrameData, (int)CaliMode.PatternCenterRow, (int)CaliMode.PatternCenterCol);
            }
            catch (Exception ex)
            {
                CalibrationStatus = $"错误: {ex.Message}";
                LogService.Instance.Error($"创建模板失败: {ex.Message}", LogSource);
                MessageBox.Show($"创建模板失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 执行N点标定命令
        /// </summary>
        [RelayCommand]
        private async Task CalibrationAsync()
        {
            // 验证前置条件
            if (!CaliMode.IsPatternTrained)
            {
                MessageBox.Show("请先创建模板", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MotionService == null || !MotionService.IsConnected)
            {
                MessageBox.Show("运动控制未连接", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (SelectedCamera == null || !SelectedCamera.IsConnected)
            {
                MessageBox.Show("相机未连接", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (CaliService == null)
            {
                MessageBox.Show("标定服务未初始化", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (SelectLens == null)
            {
                MessageBox.Show("请先选择镜头", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 检查是否正在标定
            if (calibrationTask != null && !calibrationTask.IsCompleted)
            {
                MessageBox.Show("标定正在进行中", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string magText = SelectLens.Magnification.GetDescription();

            // 确认开始标定
            var confirmResult = MessageBox.Show(
                $"即将开始9点标定\n\n" +
                $"当前镜头: {magText}\n" +
                $"移动步距: {MoveDistance} mm\n" +
                $"稳定等待: {StabilizationDelay} ms\n\n" +
                $"平台将移动到9个位置进行拍照和匹配，请确保：\n" +
                $"1. 平台移动范围安全\n" +
                $"2. 样品固定牢靠\n" +
                $"3. 对焦已完成\n\n" +
                $"是否继续？",
                "确认标定",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmResult != MessageBoxResult.Yes)
                return;

            // 开始标定
            calibrationCts = new CancellationTokenSource();
            IsCalibrating = true;

            calibrationTask = Task.Run(async () =>
            {
                await ExecuteNPointCalibrationAsync(calibrationCts.Token);
            });

            try
            {
                await calibrationTask;
            }
            catch (OperationCanceledException)
            {
                dispatcher.Invoke(() =>
                {
                    CalibrationStatus = "标定已取消";
                    MessageBox.Show("标定已取消", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                });
            }
            catch (Exception ex)
            {
                dispatcher.Invoke(() =>
                {
                    CalibrationStatus = $"标定失败: {ex.Message}";
                    MessageBox.Show($"标定失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                });
            }
            finally
            {
                IsCalibrating = false;
                calibrationCts?.Dispose();
                calibrationCts = null;
            }
        }
        int idex = 0;
        /// <summary>
        /// 执行N点标定核心逻辑
        /// </summary>
        private async Task ExecuteNPointCalibrationAsync(CancellationToken cancellationToken)
        {
            // 清除之前的标定点
            CaliMode.ClearPointPairs();
            idex = 0;
            // 获取当前位置作为中心
            double centerX = MotionService!.AxisX!.GetPosition();
            double centerY = MotionService!.AxisY!.GetPosition();

            string magText = SelectLens!.Magnification.GetDescription();
            LogService.Instance.Info($"开始N点标定 [{magText}]，中心位置: X={centerX:F4}, Y={centerY:F4}, 步距={MoveDistance}mm", LogSource);

            // 3x3网格: {0, -1, 1} 对应 {中心, 负方向, 正方向}
            int[] offsets = { 0, -1, 1 };
            int pointIndex = 0;

            try
            {
                foreach (int xOffset in offsets)
                {
                    foreach (int yOffset in offsets)
                    {
                        //关键节点检查取消请求：如果外部要求取消，直接抛异常终止任务
                        cancellationToken.ThrowIfCancellationRequested();

                        pointIndex++;
                        double targetX = centerX + MoveDistance * xOffset;
                        double targetY = centerY + MoveDistance * yOffset;

                        dispatcher.Invoke(() =>
                        {
                            CurrentPointIndex = pointIndex;
                            CalibrationStatus = $"[{magText}] 正在标定第 {pointIndex}/{TotalPoints} 点";
                        });

                        LogService.Instance.Debug($"标定点{pointIndex}: 目标位置 X={targetX:F4}, Y={targetY:F4}", LogSource);

                        // 1. 移动到目标位置
                        bool moveSuccess = await MoveToPositionAsync(targetX, targetY, cancellationToken);
                        if (!moveSuccess)
                        {
                            throw new Exception($"移动到点{pointIndex}失败");
                        }

                        // 获取实际位置
                        double actualX = MotionService.AxisX.GetPosition();
                        double actualY = MotionService.AxisY.GetPosition();
                        LogService.Instance.Debug($"标定点{pointIndex}: 实际位置 X={actualX:F4}, Y={actualY:F4}", LogSource);

                        // 2. 等待稳定
                        await Task.Delay(StabilizationDelay, cancellationToken);

                        // 3. 拍照
                        dispatcher.Invoke(() => CalibrationStatus = $"[{magText}] 第 {pointIndex}/{TotalPoints} 点 - 拍照中...");
                        idex++;
                        HObject? capturedImage = await GrabImageAsync(cancellationToken);
                        if (capturedImage == null)
                        {
                            throw new Exception($"点{pointIndex}拍照失败");
                        }


                        // 4. 模板匹配
                        dispatcher.Invoke(() => CalibrationStatus = $"[{magText}] 第 {pointIndex}/{TotalPoints} 点 - 匹配中...");

                        bool matchSuccess = CaliService!.FindShapeModel(
                            capturedImage, CaliMode,
                            out double matchRow, out double matchCol,
                            out double matchAngle, out double matchScore);



                        capturedImage.Dispose();

                        if (!matchSuccess)
                        {
                            dispatcher.Invoke(() =>
                            {
                                MessageBox.Show(
                                    $"点{pointIndex}模板匹配失败\n" +
                                    $"位置: X={actualX:F3}, Y={actualY:F3}\n\n" +
                                    "可能原因:\n" +
                                    "1. 特征移出视野\n" +
                                    "2. 对焦不清晰\n" +
                                    "3. 光照变化",
                                    "匹配失败", MessageBoxButton.OK, MessageBoxImage.Warning);
                            });
                            throw new Exception($"点{pointIndex}模板匹配失败");
                        }

                        // 5. 记录点对 (机械坐标, 像素坐标)
                        CaliMode.AddPointPair(actualX, actualY, matchCol, matchRow);

                        LogService.Instance.Info(
                            $"标定点{pointIndex}成功: 机械({actualX:F4}, {actualY:F4}) -> " +
                            $"像素({matchCol:F2}, {matchRow:F2}), 分数={matchScore:F3}", LogSource);

                        // 短暂延时显示结果
                        await Task.Delay(200, cancellationToken);
                    }
                }

                // 6. 移动回中心位置
                dispatcher.Invoke(() => CalibrationStatus = "正在移动回中心位置...");
                await MoveToPositionAsync(centerX, centerY, cancellationToken);

                // 7. 计算像素尺寸
                dispatcher.Invoke(() => CalibrationStatus = "正在计算像素尺寸...");
                var result = CaliService!.CalculatePixelSize(CaliMode);

                if (!result.Success)
                {
                    throw new Exception(result.ErrorMessage);
                }

                // 检查RMS误差
                if (result.RmsError > 5.0)
                {
                    var continueResult = MessageBoxResult.No;
                    dispatcher.Invoke(() =>
                    {
                        continueResult = MessageBox.Show(
                            $"RMS误差较大: {result.RmsError:F4} pixel\n\n" +
                            $"像素尺寸X: {result.PixelSizeX:F8} mm\n" +
                            $"像素尺寸Y: {result.PixelSizeY:F8} mm\n" +
                            $"旋转角度: {result.RotationDeg:F4}°\n\n" +
                            "是否仍要使用此标定结果？",
                            "RMS误差警告",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Warning);
                    });

                    if (continueResult != MessageBoxResult.Yes)
                    {
                        throw new Exception("用户取消：RMS误差过大");
                    }
                }

                // 8. 更新UI显示
                dispatcher.Invoke(() =>
                {
                    PixelSizeX = result.PixelSizeX;
                    PixelSizeY = result.PixelSizeY;
                    RotationDeg = result.RotationDeg;
                    RmsError = result.RmsError;

                    // 临时保存到当前镜头（未持久化）
                    if (SelectLens != null)
                    {
                        SelectLens.PixelSizeCaliResult = result;
                    }

                    // 刷新表格显示
                    RefreshPixelSizeTable();

                    CalibrationStatus = $"[{magText}] 标定完成! ";

                    MessageBox.Show(
                        $"N点标定完成！\n\n" +
                        $"镜头: {magText}\n" +
                        $"像素尺寸X: {PixelSizeX:F8} mm/pixel\n" +
                        $"像素尺寸Y: {PixelSizeY:F8} mm/pixel\n" +
                        $"旋转角度: {RotationDeg:F4}°\n" +
                        $"RMS误差: {RmsError:F4} pixel\n" +
                        $"最大误差: {result.MaxError:F4} pixel\n\n" +
                        $"点击\"保存\"按钮将结果保存到镜头配置。",
                        "标定成功",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                });

                LogService.Instance.Info(
                    $"N点标定完成 [{magText}]: PixelSizeX={result.PixelSizeX:F8}, " +
                    $"PixelSizeY={result.PixelSizeY:F8}, Rotation={result.RotationDeg:F4}°, " +
                    $"RMS={result.RmsError:F4}px", LogSource);
            }
            catch (OperationCanceledException)
            {
                // 取消时移动回中心
                try { await MoveToPositionAsync(centerX, centerY, CancellationToken.None); } catch { }
                throw;
            }
            catch (Exception)
            {
                // 出错时移动回中心
                try { await MoveToPositionAsync(centerX, centerY, CancellationToken.None); } catch { }
                throw;
            }
        }

        /// <summary>
        /// 移动到指定位置
        /// </summary>
        private async Task<bool> MoveToPositionAsync(double x, double y, CancellationToken cancellationToken)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // 移动X轴
                    if (!MotionService!.AxisX!.MoveAbsolute(x))
                    {
                        LogService.Instance.Error($"X轴移动失败，目标: {x}", LogSource);
                        return false;
                    }

                    cancellationToken.ThrowIfCancellationRequested();

                    // 移动Y轴
                    if (!MotionService.AxisY!.MoveAbsolute(y))
                    {
                        LogService.Instance.Error($"Y轴移动失败，目标: {y}", LogSource);
                        return false;
                    }

                    return true;
                }
                catch (OperationCanceledException)
                {
                    MotionService?.AxisX?.Stop();
                    MotionService?.AxisY?.Stop();
                    throw;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"移动异常: {ex.Message}", LogSource);
                    return false;
                }
            }, cancellationToken);
        }

        /// <summary>
        /// 拍照获取图像
        /// </summary>
        private async Task<HObject?> GrabImageAsync(CancellationToken cancellationToken)
        {
            return await Task.Run(() =>
            {
                try
                {
                    FrameData? capturedFrame = null;

                    if (SelectedCamera is BopixelCamera bopixelCamera)
                    {
                        capturedFrame = bopixelCamera.GrabOne(3000);
                    }

                    if (capturedFrame == null)
                    {
                        LogService.Instance.Error("拍照失败：未获取到图像", LogSource);
                        return null;
                    }

                    var bmp = capturedFrame.ToBitmap();
                    if (!Directory.Exists(Commons.AcquireImagesDir))
                    {
                        Directory.CreateDirectory(Commons.AcquireImagesDir);
                    }
                    var posx = MotionService!.AxisX.GetPosition();
                    var posy = MotionService!.AxisY.GetPosition();

                    var filePath = Path.Combine(Commons.AcquireImagesDir, $"{idex}_X_{posx}--Y_{posy}.bmp");
                    bmp.Save(filePath, ImageFormat.Bmp);

                    dispatcher.Invoke(() => CurrentFrameData = capturedFrame);

                    return capturedFrame.ToHObject();
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"拍照异常: {ex.Message}", LogSource);
                    return null;
                }
            }, cancellationToken);
        }

        /// <summary>
        /// 取消标定命令
        /// </summary>
        [RelayCommand]
        private void CancelCalibration()
        {
            if (calibrationCts != null && !calibrationCts.IsCancellationRequested)
            {
                calibrationCts.Cancel();
                LogService.Instance.Info("用户请求取消标定", LogSource);
            }
        }

        /// <summary>
        /// 保存标定结果命令
        /// </summary>
        [RelayCommand]
        private void SaveCali()
        {
            try
            {
                if (!CaliMode.IsCalibrated)
                {
                    MessageBox.Show("请先完成标定", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (SelectLens == null)
                {
                    MessageBox.Show("未选择镜头", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string magText = SelectLens.Magnification.GetDescription();

                // 更新镜头配置
                SelectLens.PixelSizeCaliResult = new PixelSizeCaliResult
                {
                    Success = true,
                    PixelSizeX = PixelSizeX,
                    PixelSizeY = PixelSizeY,
                    RotationDeg = RotationDeg,
                    RmsError = RmsError,
                    PointCount = CaliMode.PointCount
                };

                // 保存变换矩阵
                if (CaliMode.HomMat2D != null && CaliMode.HomMat2D.Length >= 6)
                {
                    SelectLens.PixelSizeCaliResult.HomMat2D = new double[6];
                    for (int i = 0; i < 6; i++)
                    {
                        SelectLens.PixelSizeCaliResult.HomMat2D[i] = CaliMode.HomMat2D[i].D;
                    }
                }

                // 保存到数据库（预留接口）
                SaveLensConfigToDatabase(SelectLens);

                // 刷新显示
                RefreshPixelSizeTable();

                CalibrationStatus = $"[{magText}] 标定结果已保存";
                MessageBox.Show($"标定结果已保存到 {magText} 镜头配置",
                    "保存成功", MessageBoxButton.OK, MessageBoxImage.Information);

                LogService.Instance.Info($"标定结果已保存: {magText}, " +
                    $"PixelSizeX={PixelSizeX:F8}, PixelSizeY={PixelSizeY:F8}", LogSource);
            }
            catch (Exception ex)
            {
                CalibrationStatus = $"保存失败: {ex.Message}";
                LogService.Instance.Error($"保存标定结果失败: {ex.Message}", LogSource);
                MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 保存镜头配置到数据库（预留接口）
        /// </summary>
        private void SaveLensConfigToDatabase(LensConfig lensConfig)
        {
            // TODO: 实现数据库保存逻辑
            string magText = lensConfig.Magnification.GetDescription();
            LogService.Instance.Info($"镜头配置保存（待实现数据库）: {magText}", LogSource);
        }

        /// <summary>
        /// 手动输入像素尺寸保存命令
        /// </summary>
        [RelayCommand]
        private void SaveManualInput()
        {
            try
            {
                if (ManualPixelSizeInput <= 0)
                {
                    MessageBox.Show("请输入有效的像素尺寸值（大于0）", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (SelectLens == null)
                {
                    MessageBox.Show("未选择镜头", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string magText = SelectLens.Magnification.GetDescription();

                // 更新像素尺寸
                SelectLens.PixelSizeCaliResult = new PixelSizeCaliResult
                {
                    Success = true,
                    PixelSizeX = ManualPixelSizeInput,
                    PixelSizeY = ManualPixelSizeInput,
                    RotationDeg = 0,
                    RmsError = 0,
                    PointCount = 0
                };

                // 保存到数据库
                SaveLensConfigToDatabase(SelectLens);

                // 更新显示
                PixelSizeX = ManualPixelSizeInput;
                PixelSizeY = ManualPixelSizeInput;
                RefreshPixelSizeTable();

                MessageBox.Show($"手动输入的像素尺寸已保存到 {magText}\n\n值: {ManualPixelSizeInput:F8} mm/pixel",
                    "保存成功", MessageBoxButton.OK, MessageBoxImage.Information);

                LogService.Instance.Info($"手动输入像素尺寸已保存: {magText}, PixelSize={ManualPixelSizeInput:F8}", LogSource);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"保存手动输入失败: {ex.Message}", LogSource);
                MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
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
        private void SaveImage()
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
                    CurrentFrameData = FrameData.FromHObject(image);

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

        [RelayCommand]
        private async Task ConnectAsync()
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
            }
            finally
            {
                IsBusy = false;
            }
        }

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
                    LogService.Instance.Info($"{SelectedCamera.Config.Name} 关闭成功", LogSource);
                }
            }
            finally
            {
                IsBusy = false;
            }
        }


        /// <summary>
        /// 执行单次采集命令
        /// </summary>
        [RelayCommand]
        private async Task SingleGrab()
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
        private async Task StopGrabAsync()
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
        private async Task ContinuousGrab()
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
        private async Task StopContinuousGrab()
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
        private async Task IOGrab()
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
                        if (bopixelCamera.ConfigureCameraIoHardwareTriggerMode("Line1"))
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

        #region 消息处理

        private void RegisterMessages()
        {
            WeakReferenceMessenger.Default.Register<RoiDrawCompletedMessage, string>(
                this,
                Commons.TOKEN_DRAW_ROI_COMPLETED,
                (recipient, message) =>
                {
                    dispatcher.Invoke(() => HandleRoiDrawCompleted(message.Value));
                });
        }

        private void HandleRoiDrawCompleted(RoiDrawResult result)
        {
            try
            {
                if (result.SourceId != LogSource) return;

                if (result.Success && result.RoiItem != null)
                {
                    AssignRoiName(result.RoiItem);
                    RoiList.Add(result.RoiItem);
                    SelectedRoi = result.RoiItem;
                    SendRefreshRoiDisplayMessage();
                }
            }
            finally
            {
                IsDrawingRoi = false;
                CurrentRoiType = RoiType.None;
            }
        }

        private void AssignRoiName(RoiItem roi)
        {
            if (string.IsNullOrEmpty(roi.Name))
            {
                string baseName = roi.Roitype switch
                {
                    RoiType.Rectangle => "矩形",
                    RoiType.RotatedRectangle => "旋转矩形",
                    RoiType.Circle => "圆形",
                    RoiType.Ellipse => "椭圆",
                    RoiType.Polygon => "多边形",
                    RoiType.FreeRegion => "自由区域",
                    _ => "ROI"
                };
                roi.Name = $"{baseName}_{++roiNameCounter}";
            }

            string originalName = roi.Name;
            int suffix = 1;
            while (RoiList.Any(r => r.Name == roi.Name))
            {
                roi.Name = $"{originalName}_{suffix++}";
            }
        }

        private void SendRefreshRoiDisplayMessage()
        {
            WeakReferenceMessenger.Default.Send(
                RefreshRoiDisplayMessage.Instance,
                Commons.TOKEN_REFRESH_ROI_DISPLAY);
        }

        #endregion

        #region ROI 绘制命令

        [RelayCommand]
        private void DrawRectangle() => SendDrawRoiRequest(RoiType.Rectangle);

        [RelayCommand]
        private void DrawRotatedRectangle() => SendDrawRoiRequest(RoiType.RotatedRectangle);

        [RelayCommand]
        private void DrawCircle() => SendDrawRoiRequest(RoiType.Circle);

        [RelayCommand]
        private void DrawEllipse() => SendDrawRoiRequest(RoiType.Ellipse);

        [RelayCommand]
        private void DrawPolygon() => SendDrawRoiRequest(RoiType.Polygon);

        [RelayCommand]
        private void DrawFreeRegion() => SendDrawRoiRequest(RoiType.FreeRegion);

        private void SendDrawRoiRequest(RoiType roiType, string color = "green")
        {
            if (CurrentFrameData == null)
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

            var request = new RoiDrawRequest
            {
                RoiType = roiType,
                Color = color,
                SourceId = LogSource,
                RequestId = Guid.NewGuid()
            };

            WeakReferenceMessenger.Default.Send(
                new DrawRoiRequestMessage(request),
                Commons.TOKEN_DRAW_ROI_REQUEST);
        }

        [RelayCommand]
        private void CancelDrawRoi()
        {
            if (!IsDrawingRoi) return;

            WeakReferenceMessenger.Default.Send<object, string>(true, Commons.TOKEN_CANCEL_ROI_DRAWING);
            IsDrawingRoi = false;
            CurrentRoiType = RoiType.None;
        }

        #endregion

        #region ROI 操作命令

        [RelayCommand]
        private void ShowSelectedRoi()
        {
            if (SelectedRoi != null) { SelectedRoi.IsVisible = true; SendRefreshRoiDisplayMessage(); }
        }

        [RelayCommand]
        private void ShowAllRoi()
        {
            foreach (var roi in RoiList) roi.IsVisible = true;
            SendRefreshRoiDisplayMessage();
        }

        [RelayCommand]
        private void HideSelectedRoi()
        {
            if (SelectedRoi != null) { SelectedRoi.IsVisible = false; SendRefreshRoiDisplayMessage(); }
        }

        [RelayCommand]
        private void HideAllRoi()
        {
            foreach (var roi in RoiList) roi.IsVisible = false;
            SendRefreshRoiDisplayMessage();
        }

        [RelayCommand]
        private void ToggleSelectedRoiVisibility()
        {
            if (SelectedRoi != null) { SelectedRoi.IsVisible = !SelectedRoi.IsVisible; SendRefreshRoiDisplayMessage(); }
        }

        [RelayCommand]
        private void DeleteSelectedRoi()
        {
            if (SelectedRoi == null) return;
            if (MessageBox.Show($"确定要删除 '{SelectedRoi.Name}' 吗？", "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                var roiToDelete = SelectedRoi;
                RoiList.Remove(roiToDelete);
                roiToDelete.Dispose();
                SelectedRoi = RoiList.FirstOrDefault();
                SendRefreshRoiDisplayMessage();
            }
        }



        [RelayCommand]
        private void ClearAllRoi()
        {
            if (RoiList.Count == 0) return;
            if (MessageBox.Show($"确定要删除所有 {RoiList.Count} 个ROI吗？", "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                foreach (var roi in RoiList) roi.Dispose();
                RoiList.Clear();
                SelectedRoi = null;
                roiNameCounter = 0;
                SendRefreshRoiDisplayMessage();
            }
        }

        [RelayCommand]
        private void DuplicateSelectedRoi()
        {
            if (SelectedRoi == null) return;
            var clonedRoi = SelectedRoi.Clone();
            AssignRoiName(clonedRoi);
            RoiList.Add(clonedRoi);
            SelectedRoi = clonedRoi;
            SendRefreshRoiDisplayMessage();
        }

        [RelayCommand]
        private void MoveRoiToTop()
        {
            if (SelectedRoi == null || RoiList.Count <= 1) return;
            var roi = SelectedRoi;
            RoiList.Remove(roi);
            RoiList.Add(roi);
            SelectedRoi = roi;
            SendRefreshRoiDisplayMessage();
        }

        [RelayCommand]
        private void MoveRoiToBottom()
        {
            if (SelectedRoi == null || RoiList.Count <= 1) return;
            var roi = SelectedRoi;
            RoiList.Remove(roi);
            RoiList.Insert(0, roi);
            SelectedRoi = roi;
            SendRefreshRoiDisplayMessage();
        }

        #endregion

        #region ROI 文件操作命令
        [RelayCommand]
        public void SaveSelectRoi()
        {
            SelectedCamera!.MFTurret!.TurretConfig!.CurrentLens.CurrentItem = SelectedRoi;
        }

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
                    SendRefreshRoiDisplayMessage();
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
                        writer.WriteLine($"X:{roi.X:F6}");
                        writer.WriteLine($"Y:{roi.Y:F6}");
                        writer.WriteLine($"Width:{roi.Width:F6}");
                        writer.WriteLine($"Height:{roi.Height:F6}");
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
                    roiNameCounter = 0;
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
                            currentRoi.X = int.Parse(value);
                            break;
                        case "COL1":
                            currentRoi.Y = int.Parse(value);
                            break;
                        case "ROW2":
                            currentRoi.Width = int.Parse(value);
                            break;
                        case "COL2":
                            currentRoi.Height = int.Parse(value);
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

            return loadedCount;
        }

        #endregion

        public (double MachineX, double MachineY) GetPiexToMachine(FrameData image, int pixeX, int pixeY)
        {

            HTuple hv_Mat = new HTuple();
            HTuple ResMachineX, ResMachineY;
            hv_Mat.Dispose();
            HOperatorSet.ReadTuple("C:/Users/Admin/Desktop/GrayMat.tup", out hv_Mat);

            double currentMachineX = MotionService!.AxisX!.GetPosition();
            double currentMachineY = MotionService!.AxisY!.GetPosition();

            int imageWidth = (int)image.Width / 2;
            int imageHeight = (int)image.Height / 2;

            HOperatorSet.AffineTransPoint2d(hv_Mat, pixeX - imageHeight, pixeY - imageWidth, out ResMachineX, out ResMachineY);

            double MachineX = currentMachineX - ResMachineX;
            double MachineY = currentMachineY - ResMachineY;
            hv_Mat.Dispose();
            ResMachineX.Dispose(); ResMachineY.Dispose();
            MotionService.AxisX.MoveAbsolute(MachineX);
            MotionService.AxisY.MoveAbsolute(MachineY);

            return (MachineX, MachineY);

        }

        #region 事件处理

        private void FrameArrived(object? sender, FrameData e)
        {
            CurrentFrameData = e;
        }

        #endregion
    }
}