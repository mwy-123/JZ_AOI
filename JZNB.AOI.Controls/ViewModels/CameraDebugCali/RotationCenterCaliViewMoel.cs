using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dm;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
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
                    SetGrabState();
                }
            }
        }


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

        private RotaionCenterThickPos selectedCalibrationPosition;

        /// <summary>
        /// 当前选择的粗定位点位
        /// </summary>
        public RotaionCenterThickPos SelectedCalibrationPosition
        {
            get { return selectedCalibrationPosition; }
            set { selectedCalibrationPosition = value; OnPropertyChanged(); }
        }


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
        #endregion

        #region 标定核心命令

        #region 粗标定

        /// <summary>
        /// 添加点位
        /// </summary>
        /// <returns></returns>
        [RelayCommand]
        public void AddCurrentPos()
        {
            double x = MotionService!.AxisX!.GetPosition();
            double y = MotionService!.AxisY!.GetPosition();

            RotationCenterCaliMode.AddPoint(x, y);
        }


        /// <summary>
        /// 移动到该点位
        /// </summary>
        /// <param name="position"></param>
        /// <returns></returns>
        [RelayCommand]
        public async Task MoveToSelectedPos(RotaionCenterThickPos? position)
        {
            // 优先使用传入的参数，否则使用选中项
            var targetPos = position ?? SelectedCalibrationPosition;

            if (targetPos == null)
            {
                LogService.Instance.Error("未选择需要运动的点位", LogSource);
                MessageBox.Show("请选择要移动的点位", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                IsBusy = true;
                CalibrationStatus = $"正在移动到点位 {targetPos.Index}...";

                // 将同步的运动操作放到后台线程执行，不阻塞UI
                bool res = await Task.Run(() => MotionService!.AxesAbsMove2D(targetPos));

                if (res)
                {
                    CalibrationStatus = $"已到达点位 {targetPos.Index}";
                    LogService.Instance.Info($"成功移动到点位 {targetPos.Index}: X={targetPos.X:F3}, Y={targetPos.Y:F3}", LogSource);
                }
                else
                {
                    CalibrationStatus = $"移动到点位 {targetPos.Index} 失败";
                    MessageBox.Show($"运动到点位 {targetPos.Index} 失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    LogService.Instance.Error($"运动到点位 {targetPos.Index} 失败", LogSource);
                }
            }
            catch (Exception ex)
            {
                CalibrationStatus = $"移动失败: {ex.Message}";
                LogService.Instance.Error($"移动到点位异常: {ex.Message}", LogSource);
                MessageBox.Show($"移动失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 开始粗标定
        /// </summary>
        /// <returns></returns>
        [RelayCommand]
        public async Task StartThickCali()
        {
            (RotationCenterCaliResult!.CenterX, RotationCenterCaliResult!.CenterY) = CaliService!.QuasiCircle(RotationCenterCaliMode);

            MotionService!.AxesAbsMove2D(new Position2D(x: RotationCenterCaliResult!.CenterX, y: RotationCenterCaliResult!.CenterY));
        }

        [RelayCommand]
        public void UpdateSelectedPos(RotaionCenterThickPos? position)
        {
            if (position == null) return;

            position.X = MotionService!.AxisX!.GetPosition();  // 获取当前X轴位置
            position.Y = MotionService!.AxisY!.GetPosition();;  // 获取当前Y轴位置
        }

        [RelayCommand]
        public void DelSelectedPos(RotaionCenterThickPos? position)
        {
            if (position == null) return;
            var selpos = RotationCenterCaliMode.ThickCaliPos.Where(s => s.Index == position!.Index).First();
            if (selpos != null)
            {
                RotationCenterCaliMode.ThickCaliPos.Remove(selpos);
            }
        }

        [RelayCommand]
        public void DelAllPos(RotaionCenterThickPos? position)
        {
            RotationCenterCaliMode.ThickCaliPos.Clear();
        }
        #endregion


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
                    MessageBox.Show(
                        $"旋转中心标定模板创建成功！\n\n" +
                        $"模板中心: ({RotationCenterCaliMode.PatternCenterRow:F2}, {RotationCenterCaliMode.PatternCenterCol:F2})\n\n" +
                        $"标定参数:\n" +
                        $"  起始角度: {RotationCenterCaliMode!.StartAngle}°\n" +
                        $"  结束角度: {RotationCenterCaliMode!.EndAngle}°\n" +
                        $"  角度步长: {RotationCenterCaliMode!.AngleStep}°\n" +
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
            if (SelectLens.PixelSizeCaliResult.PixelSizeX <= 0 || SelectLens.PixelSizeCaliResult.PixelSizeY <= 0)
            {
                var result = MessageBox.Show(
                    "当前镜头像素尺寸未标定或为0，将无法计算毫米单位的偏移量。\n\n是否继续？",
                    "警告",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result != MessageBoxResult.Yes)
                    return;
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
                $"即将开始旋转中心标定\n\n" +
                $"当前镜头: {magText}\n" +
                $"起始角度: {RotationCenterCaliMode!.StartAngle}°\n" +
                $"结束角度: {RotationCenterCaliMode!.EndAngle}°\n" +
                $"角度步长: {RotationCenterCaliMode!.AngleStep}°\n" +
                $"总标定点数: {TotalPoints}\n" +
                $"稳定等待: {RotationCenterCaliMode!.StabilizationDelay} ms\n\n" +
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

            RotationCenterCaliMode.CaliXYPos.X = MotionService!.AxisX!.GetPosition();
            RotationCenterCaliMode.CaliXYPos.Y = MotionService!.AxisY!.GetPosition();

            string magText = SelectLens!.Magnification.GetDescription();
            LogService.Instance.Info(
                $"开始旋转中心标定 [{magText}]，起始角度={RotationCenterCaliMode!.StartAngle}°, " +
                $"结束角度={RotationCenterCaliMode!.EndAngle}°, 步长={RotationCenterCaliMode!.AngleStep}°, 总点数={TotalPoints}", LogSource);

            int pointIndex = 0;
            int totalPoints = TotalPoints;

            try
            {
                // 遍历所有角度
                for (double angle = RotationCenterCaliMode!.StartAngle; angle <= RotationCenterCaliMode!.EndAngle; angle += RotationCenterCaliMode!.AngleStep)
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
                    await Task.Delay(RotationCenterCaliMode!.StabilizationDelay, cancellationToken);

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
                    RotationCenterCaliMode.AddPoint(matchCol, matchRow);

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
                int imageWidth = (int)CurrentFrameData!.Width;
                int imageHeight = (int)CurrentFrameData.Height;

                var result = CaliService!.CalculateRotationCenter(
                    RotationCenterCaliMode,
                    imageWidth, imageHeight,SelectLens.PixelSizeCaliResult);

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
                            $"旋转中心: ({result.CenterX:F2}, {result.CenterY:F2}) pixel\n" +
                            $"拟合半径: {result.FitRadiusMm:F2} pixel\n\n" +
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
                    // 临时保存到当前镜头（未持久化）

                    GlobalData.RotationCenterCaliResult = result;

                    CalibrationStatus = $"[{magText}] 标定完成!";

                    MessageBox.Show(
                        $"旋转中心标定完成！\n\n" +
                        $"镜头: {magText}\n" +
                        $"旋转中心: ({GlobalData.RotationCenterCaliResult.CenterX:F2}, {GlobalData.RotationCenterCaliResult.CenterY:F2}) pixel\n" +
                        $"拟合半径:  ({GlobalData.RotationCenterCaliResult.FitRadiusMm:F4} mm)\n" +
                        $"RMS误差: {GlobalData.RotationCenterCaliResult.RmsError:F4} pixel\n" +
                        $"最大误差: {GlobalData.RotationCenterCaliResult.MaxError:F4} pixel\n" +
                        $"标定点数: {result.PointCount}\n\n" +
                        $"点击\"保存\"按钮将结果保存到镜头配置。",
                        "标定成功",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                });

                LogService.Instance.Info(
                    $"旋转中心标定完成 [{magText}]: Center=({result.CenterX:F2}, {result.CenterY:F2}), " +
                    $"Radius={result.FitRadiusMm:F2}mm, RMS={result.RmsError:F4}px", LogSource);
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
                    double dx = point.PixelCol - result.CenterX;
                    double dy = point.PixelRow - result.CenterY;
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

                GlobalData.RotationCenterCaliResult = RotationCenterCaliResult;

                // 保存到数据库（预留接口）
                SaveRotationCenterToDatabase(SelectLens);
                MessageBox.Show(
                    $"旋转中心: ({GlobalData.RotationCenterCaliResult.CenterX:F2}, {GlobalData.RotationCenterCaliResult.CenterY:F2}) pixel\n",
                    "保存成功", MessageBoxButton.OK, MessageBoxImage.Information);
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


        /// <summary>
        /// 像素坐标转机械坐标验证
        /// </summary>
        /// <param name="image"></param>
        /// <param name="pixeX"></param>
        /// <param name="pixeY"></param>
        /// <returns></returns>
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


        #region 公共方法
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


        #region 事件处理
        private void FrameArrived(object? sender, FrameData e)
        {
            CurrentFrameData = e;
        }

        #endregion
    }
}