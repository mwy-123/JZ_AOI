using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dm;
using HalconDotNet;
using HandyControl.Controls;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Globals;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.RotationCenterCali;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Resource.Converters;
using JZNB.AOI.Service.CaliperService;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Camera.CaliService;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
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
using static Emgu.Util.Platform;
using MessageBox = HandyControl.Controls.MessageBox;

namespace JZNB.AOI.Controls.ViewModels.CameraDebugCali
{
    public partial class RotationCenterCaliViewModel : CameraViewModelBase
    {
        #region 字段
        public override string LogSource => "RotationCenterCaliViewModel";

        /// <summary>
        /// 标定任务
        /// </summary>
        private Task? calibrationTask = null;

        /// <summary>
        /// 标定取消令牌
        /// </summary>
        private CancellationTokenSource? calibrationCts = null;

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

        }
        #endregion



        #region 标定核心命令

        #region 粗标定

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
            //(double X, double Y) = CaliService!.QuasiCircle(RotationCenterCaliMode);

            //MotionService!.AxesAbsMove2D(new Position2D(x: X, y: Y));


            List<double> Rows = new List<double>();
            List<double> Cols = new List<double>();

            HTuple row = new HTuple();
            HTuple Col = new HTuple();

            HObject cross = new HObject();
            HObject image = new HObject();
            HObject region = new HObject();
            ICaliperService caliperService = NavService.Services?.GetService<ICaliperService>();

            Position2D scale = new Position2D(SelectedCamera.MFTurret.TurretConfig.CurrentLens.PixelSizeCaliResult.PixelSizeX, SelectedCamera.MFTurret.TurretConfig.CurrentLens.PixelSizeCaliResult.PixelSizeY);


            for (int i = 0; i < RotationCenterCaliMode.ThickCaliPos.Count; i++)
            {
                MotionService!.AxesAbsMove2D(new Position2D(x: RotationCenterCaliMode.ThickCaliPos[i].X, y: RotationCenterCaliMode.ThickCaliPos[i].Y));


                Thread.Sleep(300);
                CurrentFrameData = SelectedCamera?.GrabOne(500);
                image.Dispose();
                image = CurrentFrameData.ToHObject();
                HOperatorSet.GetImageSize(image, out HTuple width, out HTuple height);
                RakeCaliperInfo rakeCaliperInfo = new RakeCaliperInfo();
                rakeCaliperInfo.Threshold = 20;
                rakeCaliperInfo.Elements = 30;
                rakeCaliperInfo.Select = EdgeSelect.First;
                rakeCaliperInfo.Transition = EdgeTransition.Positive;
                rakeCaliperInfo.SetRakeParam(RoiList[i]);
                region.Dispose();
                row.Dispose(); Col.Dispose();



                caliperService.rake(image,out region, rakeCaliperInfo, out row, out Col);

                cross.Dispose();
                HOperatorSet.GenCrossContourXld(out cross, row, Col, 15, 0.37);

                for (int j = 0; j < row.Length; j++)
                {
                    Position2D currentPos =  OpenCVAlgService.GetTemplatePosOfStage(new Position2D(x: Col[j], y: row[j]), new Position2D(x: RotationCenterCaliMode.ThickCaliPos[i].X, y: RotationCenterCaliMode.ThickCaliPos[i].Y), (int)width, (int)height, scale);
                    Cols.Add(currentPos.X);
                    Rows.Add(currentPos.Y);
                }
            }

            LogService.Instance.Error("。。。。。");

            HObject contour = new HObject();

            HTuple ListRows = new HTuple();
            HTuple ListCols = new HTuple();


            foreach (var item in Rows)
            {
                HOperatorSet.TupleConcat(ListRows, item, out ListRows);
            }

            foreach (var item in Cols)
            {
                HOperatorSet.TupleConcat(ListCols, item, out ListCols);
            }

            // 步骤1：从机械坐标点生成 XLD 轮廓
            // rows 对应 Y 坐标，cols 对应 X 坐标
            HOperatorSet.GenContourPolygonXld(out contour, ListRows, ListCols);

            // 步骤2：使用代数方法拟合圆
            // Algorithm 参数说明：
            //   "algebraic" - 代数拟合，计算速度快，适合粗定位
            //   "ahuber"    - 带 Huber 权重的代数拟合，对离群点更鲁棒
            //   "atukey"    - 带 Tukey 权重的代数拟合，对离群点最鲁棒
            //   "geometric" - 几何拟合，更精确但计算量大
            HOperatorSet.FitCircleContourXld(
                contour,
                "algebraic",    // Algorithm: 代数拟合算法
                -1,             // MaxNumPoints: -1表示使用所有点
                0,              // MaxClosureDist: 最大闭合距离，0表示不闭合
                0,              // ClippingEndPoints: 裁剪端点数，0表示不裁剪
                3,              // Iterations: 迭代次数
                2,              // ClippingFactor: 裁剪因子
                out HTuple centerRow,
                out HTuple centerCol,
                out HTuple radius,
                out HTuple startPhi,
                out HTuple endPhi,
                out HTuple pointOrder);
            HOperatorSet.GenCircle(out HObject circle111, centerRow, centerCol, radius);
            HOperatorSet.Boundary(circle111, out HObject border, "inner");
            HOperatorSet.GenCrossContourXld(out HObject cor111, ListRows, ListCols, 15, 0);

            LogService.Instance.Error($"centerRow{centerRow}- centerCol{centerCol} radius{radius} ");
        }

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

                var result = CaliService!.CalculateRotationCenter( RotationCenterCaliMode,
                    imageWidth, imageHeight,SelectLens.PixelSizeCaliResult);

                RotationCenterCaliResult = result;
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
                SaveRotationCenterToDatabase(RotationCenterCaliResult);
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
        private void SaveRotationCenterToDatabase(RotationCenterCaliResult rotationCenterCaliResult)
        {

            var res = BaseDBService<RotationCenterCaliResult>.Instance!.Context.Updateable(rotationCenterCaliResult).ExecuteCommand();
            if (res > 0)
            {
                LogService.Instance.Info($"镜头配置保存成功", LogSource);
            }
            else
            {
                LogService.Instance.Info($"镜头配置保存成功", LogSource);
            }

            LogService.Instance.Info($"镜头配置保存成功", LogSource);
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

            HTuple ResMachineX, ResMachineY;

            double currentMachineX = MotionService!.AxisX!.GetPosition();
            double currentMachineY = MotionService!.AxisY!.GetPosition();

            double imageWidth = image.Width / 2;
            double imageHeight = image.Height / 2;
            SelectLens!.PixelSizeCaliResult.DoublesToMat2D();

            HOperatorSet.AffineTransPoint2d(SelectLens!.PixelSizeCaliResult.Mat2D, pixeX - imageHeight, pixeY - imageWidth, out ResMachineX, out ResMachineY);

            double MachineX = currentMachineX - ResMachineX;
            double MachineY = currentMachineY - ResMachineY;

            ResMachineX.Dispose(); ResMachineY.Dispose();
            MotionService.AxisX.MoveAbsolute(MachineX);
            MotionService.AxisY.MoveAbsolute(MachineY);

            return (MachineX, MachineY);
        }
    }
}