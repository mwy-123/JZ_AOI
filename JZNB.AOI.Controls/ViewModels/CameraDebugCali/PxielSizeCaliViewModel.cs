using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dm;
using Emgu.CV.Aruco;
using HalconDotNet;
using HandyControl.Controls;
using HandyControl.Expression.Media;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Controls.ViewModels.Motion;
using JZNB.AOI.Controls.ViewModels.Recipe;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.NinePointCali;
using JZNB.AOI.Model.Camera.RotationCenterCali;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Resource.Converters;
using JZNB.AOI.Service.CaliperService;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Camera.CaliService;
using JZNB.AOI.Service.DbService;
using JZNB.AOI.Service.Dialog;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Turret;
using Microsoft.Extensions.DependencyInjection;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using MessageBox = HandyControl.Controls.MessageBox;

namespace JZNB.AOI.Controls.ViewModels.CameraDebugCali
{
    public partial class PxielSizeCaliViewModel : CameraViewModelBase
    {

        CaliperInfo caliperInfo = new CaliperInfo();
        List<RoiItem> roiItems = new List<RoiItem>();

        private int selectRow;

        public int SelectRow
        {
            get { return selectRow; }
            set { selectRow = value; OnPropertyChanged(); }
        }


        private RowColumn crossCenterData = new RowColumn();

        /// <summary>
        /// 十字中心点位数据
        /// </summary>
        public RowColumn CrossCenterData
        {
            get { return crossCenterData; }
            set { crossCenterData = value; OnPropertyChanged(); }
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
            //HObject? capturedImage = SelectedCamera!.GrabOne(3000).ToHObject();
            //if (capturedImage == null)
            //{
            //    LogService.Instance.Error(".....");
            //}



            ////if (CurrentFrameData == null)
            ////{
            ////    LogService.Instance.Error("当前图片数据为空", LogSource);
            ////    return;
            ////}

            //建模板时先把当前选择的ROI 和 模板句柄给到  caliperInfo
            //caliperInfo.ShapeModeRoi = SelectedRoi;
            //caliperInfo.shapeModeHandle = CaliMode.ShapeModelID;

            //// 然后清除建立模板的ROI  绘制两个卡尺ROI
            //foreach (var roi in RoiList)
            //{
            //    roiItems.Add(roi);
            //}




            //if (CurrentFrameData == null)
            //{
            //    LogService.Instance.Error("当前图片数据为空", LogSource);
            //    return;
            //}
            //bool matchSuccess = CaliService!.FindShapeModel(
            //    capturedImage, (NineCaliMode)CaliMode,
            //    out double matchRow, out double matchCol,
            //    out double matchAngle, out double matchScore);

            //if (SelectRow == null || SelectCol == null || string.IsNullOrEmpty(CurrentDiePos))
            //{
            //    LogService.Instance.Error("选择数据为空", LogSource);
            //    return;
            //}

            //var bmp = CurrentFrameData.ToBitmap();
            //var posx = MotionService!.AxisX!.GetPosition();

            //var posY1 = MotionService!.AxisY!.GetPosition();
            //var posY2 = MotionService!.AxisY2!.GetPosition();
            //var posZ = MotionService!.AxisZ!.GetPosition();
            //var filePath = Path.Combine(Commons.AcquireImagesDir, $"dieRow_{SelectRow}_dieCol_{SelectCol}_stageX_{posx}_stageY1_{posY1}_stageZ_{posZ}{CurrentDiePos}.bmp");
            //bmp.Save(filePath, ImageFormat.Bmp);
            //var filePath2 = Path.Combine(Commons.AcquireImagesDir, $"dieRow_{SelectRow}_dieCol_{SelectCol}_stageX_{posx}_stageY2_{posY2}_stageZ_{posZ}{CurrentDiePos}.bmp");
            //bmp.Save(filePath2, ImageFormat.Bmp);

            ////var bmp = CurrentFrameData.ToBitmap();
            //if (!Directory.Exists(Commons.AcquireImagesDir))
            //{
            //    Directory.CreateDirectory(Commons.AcquireImagesDir);
            //}



            ////var posx = MotionService!.AxisX!.GetPosition();
            ////var posy = MotionService!.AxisY!.GetPosition();
            //Task.Run(() =>
            //{
            //    foreach (var item in data)
            //    {
            //        //isSave = false;
            //        //curdata = item;
            //        MotionService!.AxesAbsMove3D(new Position3D { X = item.X, Y = item.Y, Z = item.Z - 0.015 });
            //        Thread.Sleep(50);
            //        var bmp = CurrentFrameData.ToBitmap();
            //        var posx = MotionService!.AxisX!.GetPosition();
            //        var posy = MotionService!.AxisY!.GetPosition();
            //        //var posZ = MotionService!.AxisZ!.GetPosition();
            //        var filePath = Path.Combine(Commons.AcquireImagesDir, $"dieRow_{item.Row}_dieCol_{item.Column}_stageX_{posx}_stageY_{posy}{item.Pos}.bmp");
            //        bmp.Save(filePath, ImageFormat.Bmp);
            //    }
            //    MessageBox.Show("拍照完成");
            //});

            //var bmp = CurrentFrameData.ToBitmap();
            //var posx = MotionService!.AxisX!.GetPosition();
            //var posy = MotionService!.AxisY!.GetPosition();
            //var posZ = MotionService!.AxisZ!.GetPosition();
            //var filePath = Path.Combine(Commons.AcquireImagesDir, $"dieRow_{curdata.Row}_dieCol_{curdata.Column}_stageX_{posx}_stageY_{posy}_stageZ_{posZ}{curdata.Pos}.bmp");
            //bmp.Save(filePath, ImageFormat.Bmp);
            isSave = false;


        }
        bool isSave = false;
        [RelayCommand]
        public void TestMove()
        {
            isSave = true;
            Task.Run(() =>
            {

                while (isSave)
                {
                    MotionService!.AxesAbsMove2D(new Position2D(0, 0));
                    Thread.Sleep(500);
                    MotionService!.AxesAbsMove2D(new Position2D(400, 400));
                    Thread.Sleep(500);
                }


            });

            //int nDistance = 10;


            //List<TestPos> list = new List<TestPos>();
            //Position2D rd = new Position2D { X = Math.Round(MotionService!.AxisX!.GetPosition(), 4), Y = Math.Round(MotionService!.AxisY!.GetPosition(), 4) };
            //Position2D ru = new Position2D { X = rd.X, Y = rd.Y - nDistance };
            //Position2D lu = new Position2D { X = rd.X + nDistance, Y = rd.Y - nDistance };
            //Position2D ld = new Position2D { X = rd.X + nDistance, Y = rd.Y };

            //for (int i = 0; i < 5; i++)
            //{
            //    for (int j = 0; j < 5; j++)
            //    {

            //        int curDistance = 80;
            //        int rr = j == 4 ? 20 : 0;
            //        int cc = i == 4 ? -20 : 0;

            //        TestPos addPos = new TestPos();
            //        addPos.RightDown = new Position2D((rd.X + curDistance * j) - rr, (rd.Y - curDistance * i) - cc);
            //        addPos.RightUp = new Position2D((ru.X + curDistance * j) - rr, (ru.Y - curDistance * i) - cc);
            //        addPos.LeftUp = new Position2D((lu.X + curDistance * j) - rr, (lu.Y - curDistance * i) - cc);
            //        addPos.LeftDown = new Position2D((ld.X + curDistance * j) - rr, (ld.Y - curDistance * i) - cc);
            //        addPos.Row = i + 1;
            //        addPos.Column = j + 1;
            //        list.Add(addPos);
            //    }

            //}
            //Task.Run(() =>
            //{
            //    foreach (var item in list)
            //    {
            //        isSave = false;
            //        Position2D position2D = item.RightDown;
            //        MotionService!.AxesAbsMove2D(position2D);
            //        while (!isSave)
            //        {
            //            Thread.Sleep(500);
            //        }
            //        var bmp = CurrentFrameData.ToBitmap();
            //        var posx = MotionService!.AxisX!.GetPosition();
            //        var posy = MotionService!.AxisY!.GetPosition();

            //        var filePath = Path.Combine(Commons.AcquireImagesDir, $"dieRow_{item.Row}_dieCol_{item.Column}_stageX_{posx}_stageY_{posy}左下角.bmp");
            //        bmp.Save(filePath, ImageFormat.Bmp);
            //        Thread.Sleep(500);
            //        isSave = false;
            //        position2D = item.RightUp;
            //        MotionService!.AxesAbsMove2D(position2D);

            //        while (!isSave)
            //        {
            //            Thread.Sleep(500);
            //        }
            //        bmp = CurrentFrameData.ToBitmap();
            //        posx = MotionService!.AxisX!.GetPosition();
            //        posy = MotionService!.AxisY!.GetPosition();

            //        filePath = Path.Combine(Commons.AcquireImagesDir, $"dieRow_{item.Row}_dieCol_{item.Column}_stageX_{posx}_stageY_{posy}左上角.bmp");
            //        bmp.Save(filePath, ImageFormat.Bmp);
            //        Thread.Sleep(500);

            //        isSave = false;
            //        position2D = item.LeftUp;
            //        MotionService!.AxesAbsMove2D(position2D);
            //        while (!isSave)
            //        {
            //            Thread.Sleep(500);
            //        }
            //        bmp = CurrentFrameData.ToBitmap();
            //        posx = MotionService!.AxisX!.GetPosition();
            //        posy = MotionService!.AxisY!.GetPosition();

            //        filePath = Path.Combine(Commons.AcquireImagesDir, $"dieRow_{item.Row}_dieCol_{item.Column}_stageX_{posx}_stageY_{posy}右上角.bmp");
            //        bmp.Save(filePath, ImageFormat.Bmp);
            //        Thread.Sleep(500);

            //        isSave = false;
            //        position2D = item.LeftDown;
            //        MotionService!.AxesAbsMove2D(position2D);
            //        while (!isSave)
            //        {
            //            Thread.Sleep(500);
            //        }
            //        bmp = CurrentFrameData.ToBitmap();
            //        posx = MotionService!.AxisX!.GetPosition();
            //        posy = MotionService!.AxisY!.GetPosition();

            //        filePath = Path.Combine(Commons.AcquireImagesDir, $"dieRow_{item.Row}_dieCol_{item.Column}_stageX_{posx}_stageY_{posy}右下角.bmp");
            //        bmp.Save(filePath, ImageFormat.Bmp);
            //        Thread.Sleep(500);
            //    }
            //    MessageBox.Show("拍照完成");
            //});

            //double x, y;
            ////卡尺测量
            //(x, y) = CaliperService.GetMarkeLocal(CurrentFrameData.ToHObject(), caliperInfo.ShapeModeRoi, caliperInfo.shapeModeHandle, roiItems, 25);

            //RowColumn res = new RowColumn(y, x);

            //CrossCenterData = res;

        }

        #region 字段
        public override string LogSource => "PixelSizeCaliViewModel";

        /// <summary>
        /// 标定任务
        /// </summary>
        private Task? calibrationTask = null;

        /// <summary>
        /// 标定取消令牌
        /// </summary>
        private CancellationTokenSource? calibrationCts = null;

        #endregion

        #region 标定相关属性

        /// <summary>
        /// 标定模式数据
        /// </summary>
        [ObservableProperty]
        private NineCaliMode caliMode = new();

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
        private int stabilizationDelay = 2000;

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

        List<DieInfoTest> data = new List<DieInfoTest>();

        DieInfoTest curdata = new DieInfoTest();
        #endregion

        #region 构造函数

        public PxielSizeCaliViewModel()
        {
            Task.Run(() =>
            {
                try
                {
                    var files = Directory.GetFiles(@"E:\备份图\1225点位", "*.bmp").ToList();
                    List<DieInfoTest> list = new List<DieInfoTest>();

                    files.ForEach(str =>
                    {
                        //dieRow_21_dieCol_5_stageX - 67.064765625_stageY - 275.53044921875左上角.bmp

                        DieInfoTest info = new DieInfoTest();
                        var startIndex = str.IndexOf("dieRow_") + "dieRow_".Length;
                        var endIndex = str.IndexOf("_dieCol_");
                        var temp = str.Substring(startIndex, endIndex - startIndex);
                        info.Row = int.Parse(temp);

                        startIndex = str.IndexOf("dieCol_") + "dieCol_".Length;
                        endIndex = str.IndexOf("_stageX_");
                        temp = str.Substring(startIndex, endIndex - startIndex);
                        info.Column = int.Parse(temp);

                        startIndex = str.IndexOf("_stageX_") + "_stageX_".Length;
                        endIndex = str.IndexOf("_stageY_");
                        temp = str.Substring(startIndex, endIndex - startIndex);
                        info.X = double.Parse(temp);


                        startIndex = str.IndexOf("_stageY_") + "_stageY_".Length;
                        endIndex = str.IndexOf("_stageZ_");
                        temp = str.Substring(startIndex, endIndex - startIndex);
                        info.Y = double.Parse(temp);

                        startIndex = str.IndexOf("_stageZ_") + "_stageZ_".Length;
                        endIndex = str.IndexOf("bmp");
                        temp = str.Substring(startIndex, endIndex - startIndex).Trim(new char[] { '左', '上', '右', '下', '角', '.' });
                        info.Z = double.Parse(temp);

                        info.Pos = str.Substring(str.Length - 7, 3);

                        list.Add(info);
                    });

                    data = list.OrderBy(m => m.Row).ThenBy(m => m.Column).ToList();

                }
                catch (Exception)
                {
                    LogService.Instance.Error("读取点位文件失败");
                }
            });

        }

        #endregion

        #region 初始化方法

        /// <summary>
        /// 更新镜头列表（从当前选中相机的转塔获取）
        /// </summary>
        public override void UpdateLensList()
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

        #region 标定核心命令

        /// <summary>
        /// 创建模板命令
        /// </summary>
        [RelayCommand]
        private void CreatePattern()
        {
            HObject ho_Image, ho_ROI_0, ho_ImageReduced;

            // Local control variables 

            HTuple hv_WindowHandle = new HTuple(), hv_Row1 = new HTuple();
            HTuple hv_Column1 = new HTuple(), hv_Row2 = new HTuple();
            HTuple hv_Column2 = new HTuple(), hv_ModelID = new HTuple();
            // Initialize local and output iconic variables 
            HOperatorSet.GenEmptyObj(out ho_Image);
            HOperatorSet.GenEmptyObj(out ho_ROI_0);
            HOperatorSet.GenEmptyObj(out ho_ImageReduced);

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



                ho_ImageReduced.Dispose();
                HOperatorSet.ReduceDomain(image, region, out ho_ImageReduced);

                // 创建形状模板
                bool success = CaliService.CreateShapeModel(image, ho_ImageReduced, CaliMode);

                if (success)
                {
                    CalibrationStatus = "模板创建成功";
                    PatternRegion = region.Clone();

                    MessageBox.Show(
                        "模板创建成功！\n\n" +
                        "现在可以点击\"校准\"按钮开始N点标定。",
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
                LogService.Instance.Error($"创建模板失败: {ex.Message}", LogSource);
                MessageBox.Show($"创建模板失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
                ho_ROI_0.Dispose();
                ho_ImageReduced.Dispose();

                hv_WindowHandle.Dispose();
                hv_Row1.Dispose();
                hv_Column1.Dispose();
                hv_Row2.Dispose();
                hv_Column2.Dispose();
                hv_ModelID.Dispose();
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

            HTuple hv_width, hv_height;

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

                        if (pointIndex == 1)
                        {
                            HOperatorSet.GetImageSize(capturedImage, out hv_width, out hv_height);
                            CaliMode.PatternCenterCol = hv_width / 2;
                            CaliMode.PatternCenterRow = hv_height / 2;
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
                        CaliMode.AddPointPair(pointIndex, actualX, actualY, matchRow, matchCol);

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
                bool res = CaliService!.CalculatePixelSize(CaliMode, SelectLens.PixelSizeCaliResult);

                if (!SelectLens.PixelSizeCaliResult.Success)
                {
                    LogService.Instance.Error(SelectLens.PixelSizeCaliResult.ErrorMessage);
                }

                // 检查RMS误差
                if (SelectLens.PixelSizeCaliResult.RmsError > 5.0)
                {
                    var continueResult = MessageBoxResult.No;
                    dispatcher.Invoke(() =>
                    {
                        continueResult = MessageBox.Show(
                            $"RMS误差较大: {SelectLens.PixelSizeCaliResult.RmsError:F4} pixel\n\n" +
                            $"像素尺寸X: {SelectLens.PixelSizeCaliResult.PixelSizeX:F8} mm\n" +
                            $"像素尺寸Y: {SelectLens.PixelSizeCaliResult.PixelSizeY:F8} mm\n" +
                            $"旋转角度: {SelectLens.PixelSizeCaliResult.RotationDeg:F4}°\n\n" +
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

                    // 刷新表格显示
                    RefreshPixelSizeTable();

                    CalibrationStatus = $"[{magText}] 标定完成! ";

                    MessageBox.Show(
                        $"N点标定完成！\n\n" +
                        $"镜头: {magText}\n" +
                        $"像素尺寸X: {SelectLens!.PixelSizeCaliResult.PixelSizeX:F8} mm/pixel\n" +
                        $"像素尺寸Y: {SelectLens!.PixelSizeCaliResult.PixelSizeY:F8} mm/pixel\n" +
                        $"旋转角度: {SelectLens!.PixelSizeCaliResult.RotationDeg:F4}°\n" +
                        $"RMS误差: {SelectLens!.PixelSizeCaliResult.RmsError:F4} pixel\n" +
                        $"最大误差: {SelectLens!.PixelSizeCaliResult.MaxError:F4} pixel\n\n" +
                        $"点击\"保存\"按钮将结果保存到镜头配置。",
                        "标定成功",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                });

                LogService.Instance.Info(
                    $"N点标定完成 [{magText}]: PixelSizeX={SelectLens.PixelSizeCaliResult.PixelSizeX:F8}, " +
                    $"PixelSizeY={SelectLens.PixelSizeCaliResult.PixelSizeY:F8}, Rotation={SelectLens.PixelSizeCaliResult.RotationDeg:F4}°, " +
                    $"RMS={SelectLens.PixelSizeCaliResult.RmsError:F4}px", LogSource);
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

                // 保存到数据库
                SaveLensConfigToDatabase(SelectLens);

                // 刷新显示
                RefreshPixelSizeTable();

                CalibrationStatus = $"[{magText}] 标定结果已保存";
                MessageBox.Show($"标定结果已保存到 {magText} 镜头配置",
                    "保存成功", MessageBoxButton.OK, MessageBoxImage.Information);

                LogService.Instance.Info($"标定结果已保存: {magText}, " +
                    $"PixelSizeX={SelectLens!.PixelSizeCaliResult.PixelSizeX:F8}, PixelSizeY={SelectLens!.PixelSizeCaliResult.PixelSizeY:F8}", LogSource);
            }
            catch (Exception ex)
            {
                CalibrationStatus = $"保存失败: {ex.Message}";
                LogService.Instance.Error($"保存标定结果失败: {ex.Message}", LogSource);
                MessageBox.Show($"保存失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>
        /// 保存镜头配置到数据库
        /// </summary>
        private void SaveLensConfigToDatabase(LensConfig lensConfig)
        {
            // TODO: 实现数据库保存逻辑
            string magText = lensConfig.Magnification.GetDescription();

            var res = BaseDBService<LensConfig>.Instance!.Context.Updateable(lensConfig).ExecuteCommand();
            if (res > 0)
            {
                LogService.Instance.Info($"镜头配置保存成功: {magText}", LogSource);
            }
            else
            {
                LogService.Instance.Info($"镜头配置保存失败: {magText}", LogSource);
            }

            res = BaseDBService<PixelSizeCaliResult>.Instance!.Context.Updateable(lensConfig.PixelSizeCaliResult).ExecuteCommand();
            if (res > 0)
            {
                LogService.Instance.Info($"镜头标定结果配置保存成功: {magText}", LogSource);
            }
            else
            {
                LogService.Instance.Info($"镜头配置保存失败: {magText}", LogSource);
            }
        }

        #endregion

        public (double MachineX, double MachineY) GetPiexToMachine(FrameData image, double pixeX, double pixeY)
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

    public class DieInfoTest
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }
        public double Row { get; set; }
        public double Column { get; set; }
        public string Pos { get; set; }
    }
    public class TestPos
    {
        public Position2D RightDown { get; set; }
        public Position2D RightUp { get; set; }
        public Position2D LeftUp { get; set; }
        public Position2D LeftDown { get; set; }
        public double Row { get; set; }
        public double Column { get; set; }
    }
}