using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dm;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.RotationCenterCali;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Resource.Converters;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Camera.CaliService;
using JZNB.AOI.Service.Motion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Client;
using System;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace JZNB.AOI.Controls.ViewModels.CameraDebugCali
{
    public partial class RotationCenterCaliViewModel : ViewModelBase
    {
        #region 字段

        private readonly Dispatcher dispatcher;
        private int roiNameCounter = 0;
        public string LogSource => "RotationCenterCaliViewModel";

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
                if (selectedCamera != null)
                {
                    selectedCamera.FrameArrived -= FrameArrived;
                }

                if (SetProperty(ref selectedCamera, value))
                {
                    if (selectedCamera != null)
                    {
                        selectedCamera.FrameArrived += FrameArrived;
                    }
                    UpdateLensList();
                    OnPropertyChanged(nameof(CurrentCameraIsConnected));
                }
            }
        }

        /// <summary>
        /// 当前相机是否已连接
        /// </summary>
        public bool CurrentCameraIsConnected => SelectedCamera?.IsConnected ?? false;

        /// <summary>
        /// 当前图像数据
        /// </summary>
        [ObservableProperty]
        private FrameData? currentFrameData;

        /// <summary>
        /// 已处理的帧数
        /// </summary>
        [ObservableProperty]
        private ulong frameCount;

        /// <summary>
        /// 是否在操作
        /// </summary>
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

        #endregion

        #region 旋转中心标定相关属性

        /// <summary>
        /// 旋转中心标定模式数据
        /// </summary>
        [ObservableProperty]
        private RotationCenterCaliMode rotationCenterCaliMode = new();

        /// <summary>
        /// 旋转中心标定结果
        /// </summary>
        [ObservableProperty]
        private RotationCenterCaliResult? rotationCenterCaliResult;

        /// <summary>
        /// 起始角度 (度)
        /// </summary>
        [ObservableProperty]
        private double startAngle = 0;

        /// <summary>
        /// 结束角度 (度)
        /// </summary>
        [ObservableProperty]
        private double endAngle = 360;

        /// <summary>
        /// 角度步长 (度)
        /// </summary>
        [ObservableProperty]
        private double angleStep = 30;

        /// <summary>
        /// 稳定等待时间 (ms)
        /// </summary>
        [ObservableProperty]
        private int stabilizationDelay = 300;

        /// <summary>
        /// 旋转中心像素行坐标
        /// </summary>
        [ObservableProperty]
        private double centerRow;

        /// <summary>
        /// 旋转中心像素列坐标
        /// </summary>
        [ObservableProperty]
        private double centerCol;

        /// <summary>
        /// 旋转中心X偏移 (mm)
        /// </summary>
        [ObservableProperty]
        private double offsetX;

        /// <summary>
        /// 旋转中心Y偏移 (mm)
        /// </summary>
        [ObservableProperty]
        private double offsetY;

        /// <summary>
        /// 拟合圆半径 (pixel)
        /// </summary>
        [ObservableProperty]
        private double fitRadius;

        /// <summary>
        /// 拟合圆半径 (mm)
        /// </summary>
        [ObservableProperty]
        private double fitRadiusMm;

        /// <summary>
        /// RMS误差 (pixel)
        /// </summary>
        [ObservableProperty]
        private double rmsError;

        /// <summary>
        /// 最大误差 (pixel)
        /// </summary>
        [ObservableProperty]
        private double maxError;

        /// <summary>
        /// 像素尺寸X (mm/pixel) - 从当前镜头获取
        /// </summary>
        [ObservableProperty]
        private double pixelSizeX;

        /// <summary>
        /// 像素尺寸Y (mm/pixel) - 从当前镜头获取
        /// </summary>
        [ObservableProperty]
        private double pixelSizeY;

        /// <summary>
        /// 旋转角度 (度) - 像素尺寸标定的旋转角度
        /// </summary>
        [ObservableProperty]
        private double rotationDeg;

        /// <summary>
        /// 当前标定点索引
        /// </summary>
        [ObservableProperty]
        private int currentPointIndex;

        /// <summary>
        /// 总标定点数
        /// </summary>
        public int TotalPoints => RotationCenterCaliMode.GetTotalPointCount();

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
        /// 标定点数据集合 (用于DataGrid显示)
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<RotationCenterPointData> calibrationPointsCollection = new();

        #endregion

        #region 构造函数

        public RotationCenterCaliViewModel()
        {
            dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

            // 获取服务
            CameraService = NavService.Services?.GetRequiredService<ICameraService>();
            MotionService = NavService.Services?.GetRequiredService<IMotionService>();
            CaliService = NavService.Services?.GetRequiredService<ICaliService>();

            // 初始化相机列表
            InitializeCameras();

            // 注册消息
            RegisterMessages();

            // 初始化标定模式参数
            UpdateCaliModeParameters();
        }

        /// <summary>
        /// 初始化相机列表
        /// </summary>
        private void InitializeCameras()
        {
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
        }

        #endregion

        #region 参数更新方法

        /// <summary>
        /// 当起始角度改变时更新标定模式
        /// </summary>
        partial void OnStartAngleChanged(double value)
        {
            UpdateCaliModeParameters();
            OnPropertyChanged(nameof(TotalPoints));
        }

        /// <summary>
        /// 当结束角度改变时更新标定模式
        /// </summary>
        partial void OnEndAngleChanged(double value)
        {
            UpdateCaliModeParameters();
            OnPropertyChanged(nameof(TotalPoints));
        }

        /// <summary>
        /// 当角度步长改变时更新标定模式
        /// </summary>
        partial void OnAngleStepChanged(double value)
        {
            UpdateCaliModeParameters();
            OnPropertyChanged(nameof(TotalPoints));
        }

        /// <summary>
        /// 更新标定模式参数
        /// </summary>
        private void UpdateCaliModeParameters()
        {
            RotationCenterCaliMode.StartAngle = StartAngle;
            RotationCenterCaliMode.EndAngle = EndAngle;
            RotationCenterCaliMode.AngleStep = AngleStep;
            RotationCenterCaliMode.StabilizationDelay = StabilizationDelay;
        }

        /// <summary>
        /// 更新镜头列表
        /// </summary>
        private void UpdateLensList()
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
                            }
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
                }
                else
                {
                    PixelSizeX = 0;
                    PixelSizeY = 0;
                    RotationDeg = 0;
                }

                // 更新旋转中心标定结果显示
                if (SelectLens?.RotationCenterCaliResult != null)
                {
                    var rcResult = SelectLens.RotationCenterCaliResult;
                    CenterRow = rcResult.CenterRow;
                    CenterCol = rcResult.CenterCol;
                    OffsetX = rcResult.OffsetX;
                    OffsetY = rcResult.OffsetY;
                    FitRadius = rcResult.FitRadius;
                    FitRadiusMm = rcResult.FitRadiusMm;
                    RmsError = rcResult.RmsError;
                    MaxError = rcResult.MaxError;
                }
                else
                {
                    CenterRow = CenterCol = 0;
                    OffsetX = OffsetY = 0;
                    FitRadius = FitRadiusMm = 0;
                    RmsError = MaxError = 0;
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
                CalibrationStatus = "正在创建旋转中心标定模板...";

                // 获取当前图像
                using HObject image = CurrentFrameData.ToHObject();

                // 使用选中的ROI作为模板区域
                HObject region = SelectedRoi.Region.Clone();

                // 创建旋转中心标定模板
                bool success = CaliService.CreateRotationCenterPattern(image, region, RotationCenterCaliMode);

                if (success)
                {
                    CalibrationStatus = "模板创建成功";

                    // 更新参数
                    UpdateCaliModeParameters();

                    MessageBox.Show(
                        $"旋转中心标定模板创建成功！\n\n" +
                        $"模板中心: ({RotationCenterCaliMode.PatternCenterRow:F2}, {RotationCenterCaliMode.PatternCenterCol:F2})\n\n" +
                        $"标定参数:\n" +
                        $"  起始角度: {StartAngle}°\n" +
                        $"  结束角度: {EndAngle}°\n" +
                        $"  角度步长: {AngleStep}°\n" +
                        $"  总标定点数: {TotalPoints}\n\n" +
                        "现在可以点击\"校准\"按钮开始自动标定。",
                        "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    CalibrationStatus = "模板创建失败";
                    MessageBox.Show("模板创建失败，请检查ROI区域是否包含足够的特征",
                        "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                CalibrationStatus = $"错误: {ex.Message}";
                LogService.Instance.Error($"创建旋转中心模板失败: {ex.Message}", LogSource);
                MessageBox.Show($"创建模板失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 执行旋转中心标定命令
        /// </summary>
        [RelayCommand]
        private async Task CalibrationAsync()
        {
            // 验证前置条件
            if (!RotationCenterCaliMode.IsPatternTrained)
            {
                MessageBox.Show("请先创建模板", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MotionService == null || !MotionService.IsConnected)
            {
                MessageBox.Show("运动控制未连接", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 检查R轴是否存在
            if (MotionService.AxisR == null)
            {
                MessageBox.Show("R轴（旋转轴）未配置", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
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

            // 检查像素尺寸是否已标定
            if (PixelSizeX <= 0 || PixelSizeY <= 0)
            {
                var result = MessageBox.Show(
                    "当前镜头像素尺寸未标定或为0，将无法计算毫米单位的偏移量。\n\n是否继续？",
                    "警告",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result != MessageBoxResult.Yes)
                    return;
            }

            // 检查是否正在标定
            if (calibrationTask != null && !calibrationTask.IsCompleted)
            {
                MessageBox.Show("标定正在进行中", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string magText = SelectLens.Magnification.GetDescription();

            // 更新参数
            UpdateCaliModeParameters();

            // 确认开始标定
            var confirmResult = MessageBox.Show(
                $"即将开始旋转中心标定\n\n" +
                $"当前镜头: {magText}\n" +
                $"起始角度: {StartAngle}°\n" +
                $"结束角度: {EndAngle}°\n" +
                $"角度步长: {AngleStep}°\n" +
                $"总标定点数: {TotalPoints}\n" +
                $"稳定等待: {StabilizationDelay} ms\n\n" +
                $"R轴将旋转到各个角度进行拍照和匹配，请确保：\n" +
                $"1. R轴旋转范围安全\n" +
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
                await ExecuteRotationCenterCalibrationAsync(calibrationCts.Token);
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

        /// <summary>
        /// 执行旋转中心标定核心逻辑
        /// </summary>
        private async Task ExecuteRotationCenterCalibrationAsync(CancellationToken cancellationToken)
        {
            // 清除之前的标定点
            RotationCenterCaliMode.ClearPoints();
            dispatcher.Invoke(() => CalibrationPointsCollection.Clear());

            // 获取当前R轴位置（标定完成后回到此位置）
            double originalRPosition = MotionService!.AxisR!.GetPosition();

            string magText = SelectLens!.Magnification.GetDescription();
            LogService.Instance.Info(
                $"开始旋转中心标定 [{magText}]，起始角度={StartAngle}°, " +
                $"结束角度={EndAngle}°, 步长={AngleStep}°, 总点数={TotalPoints}", LogSource);

            int pointIndex = 0;
            int totalPoints = TotalPoints;

            try
            {
                // 遍历所有角度
                for (double angle = StartAngle; angle <= EndAngle; angle += AngleStep)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    pointIndex++;

                    dispatcher.Invoke(() =>
                    {
                        CurrentPointIndex = pointIndex;
                        CalibrationStatus = $"[{magText}] 正在标定第 {pointIndex}/{totalPoints} 点 (角度: {angle}°)";
                    });

                    LogService.Instance.Debug($"标定点{pointIndex}: 目标角度 {angle}°", LogSource);

                    // 1. 移动R轴到目标角度
                    bool moveSuccess = await MoveRAxisToAngleAsync(angle, cancellationToken);
                    if (!moveSuccess)
                    {
                        throw new Exception($"R轴移动到角度 {angle}° 失败");
                    }

                    // 获取实际角度
                    double actualAngle = MotionService.AxisR.GetPosition();
                    LogService.Instance.Debug($"标定点{pointIndex}: 实际角度 {actualAngle}°", LogSource);

                    // 2. 等待稳定
                    await Task.Delay(StabilizationDelay, cancellationToken);

                    // 3. 拍照
                    dispatcher.Invoke(() => CalibrationStatus = $"[{magText}] 第 {pointIndex}/{totalPoints} 点 - 拍照中...");

                    HObject? capturedImage = await GrabImageAsync(cancellationToken);
                    if (capturedImage == null)
                    {
                        throw new Exception($"角度 {angle}° 拍照失败");
                    }

                    // 4. 模板匹配
                    dispatcher.Invoke(() => CalibrationStatus = $"[{magText}] 第 {pointIndex}/{totalPoints} 点 - 匹配中...");

                    bool matchSuccess = CaliService!.FindRotationCenterPattern(
                        capturedImage, RotationCenterCaliMode,
                        out double matchRow, out double matchCol,
                        out double matchAngle, out double matchScore);

                    capturedImage.Dispose();

                    if (!matchSuccess)
                    {
                        dispatcher.Invoke(() =>
                        {
                            MessageBox.Show(
                                $"角度 {angle}° 模板匹配失败\n\n" +
                                "可能原因:\n" +
                                "1. 特征移出视野\n" +
                                "2. 对焦不清晰\n" +
                                "3. 光照变化\n" +
                                "4. 旋转角度过大导致特征变形",
                                "匹配失败", MessageBoxButton.OK, MessageBoxImage.Warning);
                        });
                        throw new Exception($"角度 {angle}° 模板匹配失败");
                    }

                    // 5. 记录标定点
                    RotationCenterCaliMode.AddPoint(actualAngle, matchRow, matchCol, matchScore);

                    // 6. 更新UI显示
                    int currentIndex = pointIndex;
                    dispatcher.Invoke(() =>
                    {
                        CalibrationPointsCollection.Add(new RotationCenterPointData
                        {
                            Index = currentIndex,
                            Angle = actualAngle,
                            PixelRow = matchRow,
                            PixelCol = matchCol,
                            MatchScore = matchScore,
                            DistanceToCenter = 0, // 标定完成后计算
                            RadiusError = 0,
                            IsValid = true
                        });
                    });

                    LogService.Instance.Info(
                        $"标定点{pointIndex}成功: 角度={actualAngle:F2}° -> " +
                        $"像素({matchCol:F2}, {matchRow:F2}), 分数={matchScore:F3}", LogSource);

                    // 短暂延时
                    await Task.Delay(100, cancellationToken);
                }

                // 7. 移动回原始位置
                dispatcher.Invoke(() => CalibrationStatus = "正在移动回原始位置...");
                await MoveRAxisToAngleAsync(originalRPosition, cancellationToken);

                // 8. 计算旋转中心
                dispatcher.Invoke(() => CalibrationStatus = "正在计算旋转中心...");

                // 获取图像尺寸
                int imageWidth = (int)CurrentFrameData.Width;
                int imageHeight = (int)CurrentFrameData.Height;

                var result = CaliService!.CalculateRotationCenter(
                    RotationCenterCaliMode,
                    imageWidth, imageHeight,
                    PixelSizeX > 0 ? PixelSizeX : 0.01,  // 默认值
                    PixelSizeY > 0 ? PixelSizeY : 0.01);

                if (!result.Success)
                {
                    throw new Exception(result.ErrorMessage);
                }

                // 9. 验证结果并更新误差显示
                double[] errors = CaliService.ValidateRotationCenter(RotationCenterCaliMode, result);
                UpdateCalibrationPointsWithErrors(result, errors);

                // 10. 检查RMS误差
                if (result.RmsError > 5.0)
                {
                    var continueResult = MessageBoxResult.No;
                    dispatcher.Invoke(() =>
                    {
                        continueResult = MessageBox.Show(
                            $"RMS误差较大: {result.RmsError:F4} pixel\n\n" +
                            $"旋转中心: ({result.CenterCol:F2}, {result.CenterRow:F2}) pixel\n" +
                            $"偏移量: X={result.OffsetX:F4}mm, Y={result.OffsetY:F4}mm\n" +
                            $"拟合半径: {result.FitRadius:F2} pixel\n\n" +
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

                // 11. 更新UI显示
                dispatcher.Invoke(() =>
                {
                    RotationCenterCaliResult = result;
                    CenterRow = result.CenterRow;
                    CenterCol = result.CenterCol;
                    OffsetX = result.OffsetX;
                    OffsetY = result.OffsetY;
                    FitRadius = result.FitRadius;
                    FitRadiusMm = result.FitRadiusMm;
                    RmsError = result.RmsError;
                    MaxError = result.MaxError;

                    // 临时保存到当前镜头（未持久化）
                    if (SelectLens != null)
                    {
                        SelectLens.RotationCenterCaliResult = result;
                    }

                    CalibrationStatus = $"[{magText}] 标定完成!";

                    MessageBox.Show(
                        $"旋转中心标定完成！\n\n" +
                        $"镜头: {magText}\n" +
                        $"旋转中心: ({CenterCol:F2}, {CenterRow:F2}) pixel\n" +
                        $"相对图像中心偏移:\n" +
                        $"  X: {OffsetX:F4} mm\n" +
                        $"  Y: {OffsetY:F4} mm\n" +
                        $"拟合半径: {FitRadius:F2} pixel ({FitRadiusMm:F4} mm)\n" +
                        $"RMS误差: {RmsError:F4} pixel\n" +
                        $"最大误差: {MaxError:F4} pixel\n" +
                        $"标定点数: {result.PointCount}\n\n" +
                        $"点击\"保存\"按钮将结果保存到镜头配置。",
                        "标定成功",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                });

                LogService.Instance.Info(
                    $"旋转中心标定完成 [{magText}]: Center=({result.CenterCol:F2}, {result.CenterRow:F2}), " +
                    $"Offset=({result.OffsetX:F4}, {result.OffsetY:F4})mm, " +
                    $"Radius={result.FitRadius:F2}px, RMS={result.RmsError:F4}px", LogSource);
            }
            catch (OperationCanceledException)
            {
                // 取消时移动回原始位置
                try { await MoveRAxisToAngleAsync(originalRPosition, CancellationToken.None); } catch { }
                throw;
            }
            catch (Exception)
            {
                // 出错时移动回原始位置
                try { await MoveRAxisToAngleAsync(originalRPosition, CancellationToken.None); } catch { }
                throw;
            }
        }

        /// <summary>
        /// 更新标定点的误差显示
        /// </summary>
        private void UpdateCalibrationPointsWithErrors(RotationCenterCaliResult result, double[] errors)
        {
            dispatcher.Invoke(() =>
            {
                for (int i = 0; i < CalibrationPointsCollection.Count && i < errors.Length; i++)
                {
                    var point = CalibrationPointsCollection[i];

                    // 计算到圆心的距离
                    double dx = point.PixelCol - result.CenterCol;
                    double dy = point.PixelRow - result.CenterRow;
                    point.DistanceToCenter = Math.Sqrt(dx * dx + dy * dy);

                    // 与拟合圆半径的误差
                    point.RadiusError = errors[i];

                    // 判断是否有效（误差过大标记为无效）
                    point.IsValid = Math.Abs(errors[i]) < 3.0; // 3像素阈值
                }
            });
        }

        /// <summary>
        /// 移动R轴到指定角度
        /// </summary>
        private async Task<bool> MoveRAxisToAngleAsync(double angle, CancellationToken cancellationToken)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!MotionService!.AxisR!.MoveAbsolute(angle))
                    {
                        LogService.Instance.Error($"R轴移动失败，目标角度: {angle}", LogSource);
                        return false;
                    }
                    return true;
                }
                catch (OperationCanceledException)
                {
                    MotionService?.AxisR?.Stop();
                    throw;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"R轴移动异常: {ex.Message}", LogSource);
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
                LogService.Instance.Info("用户请求取消旋转中心标定", LogSource);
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
                if (!RotationCenterCaliMode.IsCalibrated || RotationCenterCaliResult == null)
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

                // 保存到镜头配置
                SelectLens.RotationCenterCaliResult = RotationCenterCaliResult;

                // 保存到数据库（预留接口）
                SaveRotationCenterToDatabase(SelectLens);

                CalibrationStatus = $"[{magText}] 旋转中心标定结果已保存";
                MessageBox.Show(
                    $"旋转中心标定结果已保存到 {magText} 镜头配置\n\n" +
                    $"旋转中心: ({CenterCol:F2}, {CenterRow:F2}) pixel\n" +
                    $"偏移量: X={OffsetX:F4}mm, Y={OffsetY:F4}mm",
                    "保存成功", MessageBoxButton.OK, MessageBoxImage.Information);

                LogService.Instance.Info($"旋转中心标定结果已保存: {magText}, " +
                    $"Center=({CenterCol:F2}, {CenterRow:F2})", LogSource);
            }
            catch (Exception ex)
            {
                CalibrationStatus = $"保存失败: {ex.Message}";
                LogService.Instance.Error($"保存旋转中心标定结果失败: {ex.Message}", LogSource);
                MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 保存旋转中心到数据库（预留接口）
        /// </summary>
        private void SaveRotationCenterToDatabase(LensConfig lensConfig)
        {
            // TODO: 实现数据库保存逻辑
            string magText = lensConfig.Magnification.GetDescription();
            LogService.Instance.Info($"旋转中心配置保存（待实现数据库）: {magText}", LogSource);
        }

        #endregion


        public (double MachineX, double MachineY) GetPiexToMachine(FrameData image,int pixeX, int pixeY)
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
            return (MachineX, MachineY);
        }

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

                await Task.Delay(100);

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
        [RelayCommand]
        private async Task CameraSelectionChangedAsync()
        {
            if (SelectedCamera == null) return;

            try
            {
                IsBusy = true;
                OnPropertyChanged(nameof(CurrentCameraIsConnected));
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
        private void SaveImage()
        {
            if (CurrentFrameData == null) return;

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "BMP图像|*.bmp|PNG图像|*.png|JPEG图像|*.jpg|TIFF图像|*.tiff|所有文件|*.*",
                DefaultExt = ".bmp",
                FileName = $"RotationCenter_{DateTime.Now:yyyyMMdd_HHmmss}"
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

        [RelayCommand]
        private void SaveRoi()
        {
            // TODO: 实现ROI保存
            LogService.Instance.Info("保存ROI（待实现）", LogSource);
        }

        [RelayCommand]
        private void LoadRoi()
        {
            // TODO: 实现ROI加载
            LogService.Instance.Info("加载ROI（待实现）", LogSource);
        }

        #endregion

        #region 事件处理

        private void FrameArrived(object? sender, FrameData e)
        {
            CurrentFrameData = e;
        }

        #endregion
    }
}