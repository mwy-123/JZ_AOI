using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Algo;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.RecipeModel.Crack;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.Recipe.Crack.Helpers;
using JZNB.AOI.Recipe.Crack.Interface;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using SqlSugar;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Recipe.Crack.ViewModel
{
    public partial class TrainGoldenViewModel : CrackChildVMlBase
    {
        [ObservableProperty]
        private ICrackContext crackBaseData;

        public override string LogSource => "TrainGoldenVM";

        #region 属性
        private bool isSaveImageEnable;
        /// <summary>
        /// 是否需要保存原始图片
        /// </summary>
        public bool IsSaveImageEnable
        {
            get { return isSaveImageEnable; }
            set { isSaveImageEnable = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 训练任务是否正在运行
        /// </summary>
        [ObservableProperty]
        private bool isTraining = false;

        private bool isEnableMultiTemplateTrainning;
        /// <summary>
        /// 是否开启多模板匹配
        /// </summary>
        public bool IsEnableMultiTemplateTrainning
        {
            get { return isEnableMultiTemplateTrainning; }
            set { isEnableMultiTemplateTrainning = value; OnPropertyChanged(); }
        }

        private int dieMininumNumber = 9;
        /// <summary>
        /// Unit选择 最小数量
        /// </summary>
        public int DieMininumNumber
        {
            get { return dieMininumNumber; }
            set { dieMininumNumber = value; OnPropertyChanged(); }
        }

        private double gddMatchThreshValue = 0.93;
        /// <summary>
        /// 匹配阈值
        /// </summary>
        public double GddMatchThreshValue
        {
            get { return gddMatchThreshValue; }
            set
            {
                if (value > 0 && value < 1)
                {
                    gddMatchThreshValue = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 填充像素数量，用于图像边缘处理
        /// </summary>
        public int PadNum
        {
            get { return padNum; }
            set { padNum = value; OnPropertyChanged(); }
        }
        private int padNum = 50;



        /// <summary>
        /// 当前显示的黄金模板图像
        /// </summary>
        [ObservableProperty]
        private HImage currentgoldDieImage;



        /// <summary>
        /// 当前黄金模板索引（多模板时）
        /// </summary>
        [ObservableProperty]
        private int curGoldenIndex = 0;

        private CancellationTokenSource trainCancellationTokenSource;

        /// <summary>
        /// 高阈值比率
        /// </summary>
        public double HighGddRatio
        {
            get { return highGddRatio; }
            set { highGddRatio = value; OnPropertyChanged(); }
        }
        private double highGddRatio = 1.7;

        /// <summary>
        /// 低阈值比率
        /// </summary>
        public double LowGddRatio
        {
            get { return lowGddRatio; }
            set { lowGddRatio = value; OnPropertyChanged(); }
        }
        private double lowGddRatio = 0.3;

        private int trainValue;
        /// <summary>
        /// 进度条的当前位置
        /// </summary>
        public int TrainValue
        {
            get { return trainValue; }
            set
            {
                if (0 <= value)
                {
                    trainValue = value;
                    OnPropertyChanged();
                    TrainProgress = TrainValue + "/" + SelectedTrainDieNum;
                }
            }
        }

        private string trainProgress = "";
        public string TrainProgress
        {
            get { return trainProgress; }
            set { trainProgress = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 进度条的总数
        /// </summary>
        public int SelectedTrainDieNum
        {
            get { return selectedTrainDieNum; }
            set
            {
                if (dieMininumNumber <= value)
                {
                    selectedTrainDieNum = value;
                    OnPropertyChanged();
                }
                else
                {
                    LogService.Instance.Error("训练Unit数量不能小于最小数量", LogSource);
                }
            }
        }
        private int selectedTrainDieNum = 9;




        private HImage preGoldDieImage;



        /// <summary>
        /// X方向模糊系数
        /// </summary>
        [ObservableProperty]
        private int gddVagueValueX = 1;

        /// <summary>
        /// Y方向模糊系数
        /// </summary>
        [ObservableProperty]
        private int gddVagueValueY = 1;

        /// <summary>
        /// 多模板训练行数
        /// </summary>
        [ObservableProperty]
        private int multiTrainningRowCount = 1;

        /// <summary>
        /// 多模板训练列数
        /// </summary>
        [ObservableProperty]
        private int multiTrainningColCount = 1;
        #endregion

        #region 构造函数
        public TrainGoldenViewModel(ICrackContext crackBaseData) : base(crackBaseData)
        {
            CrackBaseData = crackBaseData;
        }
        #endregion

        #region 命令
        [RelayCommand]
        private void ClearSelectDie()
        { 
            
        }

        /// <summary>
        /// 开始训练
        /// </summary>
        [RelayCommand]
        private async Task StartTrainAsync()
        {
            if (IsTraining)
            {
                LogService.Instance.Warn("训练正在进行中，请稍候...", LogSource);
                return;
            }

            // 初始化取消令牌
            trainCancellationTokenSource?.Cancel();
            trainCancellationTokenSource = new CancellationTokenSource();

            try
            {
                IsTraining = true;

                // ==================== 1. 参数验证 ====================
                if (!ValidateTrainParameters())
                {
                    return;
                }
                if (CrackInfo.SetRegionInterestConfig != null)
                {
                    if (CrackInfo.SetRegionInterestConfig.ZoneDefectParamaList.Count > 0)
                    {
                        CrackInfo.SetRegionInterestConfig.ZoneDefectParamaList.Clear();
                    }
                }

                // ==================== 2. 清空训练计数 ====================
                ResetTrainCounts();

                // ==================== 3. 初始化进度 ====================
                TrainValue = 1;
                SelectedTrainDieNum = CrackInfo.SelectUnitLists.Count * CrackInfo.SelectUnitLists.First().DieInfos.Count;
                foreach (var image in TrainGoldenConfig.GoldDieImages)
                {
                    image?.Dispose();
                }
                TrainGoldenConfig.GoldDieImages.Clear();

                // ==================== 4. 执行训练 ====================
                // 一个Unit里面有几个Die，就循环几次，每次生成一个黄金模板
                int totalDieCount = CrackInfo.SelectCreateGoldenDieConfig.DieInfoList.Count;

                for (int dieIndex = 0; dieIndex < totalDieCount; dieIndex++)
                {
                    if (trainCancellationTokenSource.Token.IsCancellationRequested)
                    {
                        LogService.Instance.Warn("训练已取消", LogSource);
                        return;
                    }

                    LogService.Instance.Info($"开始训练 Die{dieIndex + 1}/{totalDieCount}...", LogSource);

                    // 收集所有选中Unit中对应位置的Die
                    List<DieInfo> dieList = CollectDiesAtIndex(dieIndex);

                    if (dieList.Count < DieMininumNumber)
                    {
                        LogService.Instance.Error($"Die{dieIndex + 1} 训练样本不足，需要至少{DieMininumNumber}个，实际{dieList.Count}个", LogSource);
                        return;
                    }

                    // 重置当前Die的进度
                    TrainValue = 0;

                    if (IsEnableMultiTemplateTrainning)
                    {
                        // 多模板训练
                        await RunMultiTemplateTrainAsync(dieList, dieIndex);
                    }
                    else
                    {
                        // 单模板训练
                        bool success = await Task.Run(() =>
                            RunSingleTemplateTrain(dieList, dieIndex, out HImage resultImage));

                        if (success && TrainGoldenConfig.GoldDieImages.Count > dieIndex && TrainGoldenConfig.GoldDieImages[dieIndex] != null)
                        {
                            // 显示最后生成的模板
                            CurrentgoldDieImage = TrainGoldenConfig.GoldDieImages[dieIndex];
                            CrackBaseData.CurrentFrameData = FrameData.FromHObject(CurrentgoldDieImage);

                            LogService.Instance.Info($"Die{dieIndex + 1} 单模板训练完成！", LogSource);
                        }
                        else
                        {
                            LogService.Instance.Error($"Die{dieIndex + 1} 训练失败", LogSource);
                        }
                    }
                }

                // ==================== 5. 显示结果 ====================
                if (TrainGoldenConfig.GoldDieImages.Count > 0)
                {
                    CurrentgoldDieImage = TrainGoldenConfig.GoldDieImages[0];
                    CrackBaseData.CurrentFrameData = FrameData.FromHObject(CurrentgoldDieImage);
                    LogService.Instance.Info($"所有Die训练完成，共生成{TrainGoldenConfig.GoldDieImages.Count}个黄金模板", LogSource);
                }
            }
            catch (OperationCanceledException)
            {
                LogService.Instance.Warn("训练已取消", LogSource);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"训练异常: {ex.Message}\n{ex.StackTrace}", LogSource);
            }
            finally
            {
                IsTraining = false;
            }
        }

        /// <summary>
        /// 取消训练
        /// </summary>
        [RelayCommand]
        private void CancelTrain()
        {
            trainCancellationTokenSource?.Cancel();
            LogService.Instance.Info("正在取消训练...", LogSource);
        }
        #endregion


        #region 训练核心方法
        /// <summary>
        /// 验证训练参数
        /// </summary>
        private bool ValidateTrainParameters()
        {
            if (CrackBaseData.CurrentRecipe == null || CrackInfo == null)
            {
                LogService.Instance.Error("请先加载Recipe", LogSource);
                return false;
            }

            if (CrackCreateGoldenConfig.SiteMapList == null || CrackCreateGoldenConfig.SiteMapList.Count == 0 || CrackCreateGoldenConfig.SiteMapList.All(s => s.Count == 0))
            {
                LogService.Instance.Error("请先初始化检测区域（Site划分）", LogSource);
                return false;
            }

            if (CrackCreateGoldenConfig.DieStitchImageList == null || CrackCreateGoldenConfig.DieStitchImageList.Count == 0)
            {
                LogService.Instance.Error("请先生成Die拼接图", LogSource);
                return false;
            }

            if (SelectLens?.PixelSizeCaliResult == null || SelectLens.PixelSizeCaliResult.PixelSizeX <= 0)
            {
                LogService.Instance.Error("当前镜头未进行像素标定", LogSource);
                return false;
            }

            if (CrackInfo.SelectUnitLists == null || CrackInfo.SelectUnitLists.Count < DieMininumNumber)
            {
                LogService.Instance.Error($"训练Unit数量不足，需要至少{DieMininumNumber}个", LogSource);
                return false;
            }

            if (SelectCreateGoldenDieConfig.DieInfoList == null || SelectCreateGoldenDieConfig.DieInfoList.Count == 0)
            {
                LogService.Instance.Error("请先加载Unit Map", LogSource);
                return false;
            }

            // 检查每个选中Unit的Die数量是否一致
            int expectedDieCount = SelectCreateGoldenDieConfig.DieInfoList.Count;
            foreach (var unit in CrackInfo.SelectUnitLists)
            {
                if (unit.DieInfos == null || unit.DieInfos.Count != expectedDieCount)
                {
                    LogService.Instance.Error($"Unit {unit} 的Die数量与预期不符", LogSource);
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 重置训练计数
        /// </summary>
        private void ResetTrainCounts()
        {
            foreach (var siteList in CrackCreateGoldenConfig.SiteMapList)
            {
                foreach (var site in siteList)
                {
                    site.TrainCount = 0;
                }
            }
        }

        /// <summary>
        /// 收集指定索引位置的所有Die
        /// </summary>
        private List<DieInfo> CollectDiesAtIndex(int dieIndex)
        {
            List<DieInfo> dieList = new List<DieInfo>();
            foreach (var unit in CrackInfo.SelectUnitLists)
            {
                if (unit.DieInfos != null && dieIndex < unit.DieInfos.Count)
                {
                    dieList.Add(unit.DieInfos[dieIndex]);
                }
            }
            return dieList;
        }

        /// <summary>
        /// 单模板训练核心逻辑
        /// </summary>
        private bool RunSingleTemplateTrain(List<DieInfo> dieList, int dieIndex, out HImage resultImage)
        {
            resultImage = null;
            var token = trainCancellationTokenSource.Token;
            IntPtr gt = IntPtr.Zero;
            Magnification magnification = CrackInfo.SelectedMagnification;
            CameraType cameraType = CrackInfo.SelectedCameraType;

            try
            {
                // ==================== 1. 创建黄金模板对象 ====================
                gt = GoldenTemplate.GoldenTemplate_Create();
                if (gt == IntPtr.Zero)
                {
                    LogService.Instance.Error("创建黄金模板对象失败", LogSource);
                    return false;
                }

                // ==================== 2. 设置基准Die图像 ====================
                if (CrackCreateGoldenConfig.DieStitchImageList == null || dieIndex >= CrackCreateGoldenConfig.DieStitchImageList.Count || CrackCreateGoldenConfig.DieStitchImageList[dieIndex] == null)
                {
                    LogService.Instance.Error($"Die{dieIndex + 1} 拼接图不存在", LogSource);
                    return false;
                }

                JZMat roughDieMat = FrameData.HImageToJZMat(CrackCreateGoldenConfig.DieStitchImageList[dieIndex]);
                GoldenTemplate.GoldenTemplate_SetRoughDie(gt, roughDieMat);

                // ==================== 3. 设置对位区域（如果启用）====================
                if (CrackCreateGoldenConfig.OptimizeGddTrain)
                {
                    if (CrackCreateGoldenConfig.DieMarkPosImagePath =="" ||
                        !File.Exists(CrackCreateGoldenConfig.DieMarkPosImagePath))
                    {
                        LogService.Instance.Error($"未找到已经保存的标记区域！", LogSource);
                        return false;
                    }


                    HOperatorSet.ReadImage(out HObject posImage, CrackCreateGoldenConfig.DieMarkPosImagePath);
                    if (posImage != null)
                    {
                        JZMat posMat = FrameData.HImageToJZMat(new HImage(posImage));
                        GoldenTemplate.GoldenTemplate_SetPosZone(gt, posMat);
                        posImage.Dispose();
                        LogService.Instance.Info($"已加载对位区域: {CrackCreateGoldenConfig.DieMarkPosImagePath}", LogSource);
                    }

                }

                // ==================== 4. 设置匹配阈值 ====================
                GoldenTemplate.GoldenTemplate_SetGoldThresh(gt, GddMatchThreshValue);

                // ==================== 5. 初始化黄金模板向量 ====================
                GoldenTemplate.InitilizeGoldenDieVecSomeDie(
                    gt,
                    dieList.Count * 4,
                    PadNum,
                    HighGddRatio,
                    LowGddRatio);

                // ==================== 6. 获取参数 ====================
                Position2D scale = CameraService.GetPixelEquivalentByCameraAndLens(cameraType, magnification);
                var imageSize = CameraService.GetCameraImageSize(cameraType);

                int rowNum = CrackCreateGoldenConfig.RowNums[dieIndex];
                int colNum = CrackCreateGoldenConfig.ColNums[dieIndex];
                double stepRow = CrackCreateGoldenConfig.StepRows[dieIndex];
                double stepCol = CrackCreateGoldenConfig.StepCols[dieIndex];

                // Die重叠像素转换的物理距离mm
                double outsidePhysicsOffsetX = CrackCreateGoldenConfig.RowOutsideOverlapPix * scale.X;
                double outsidePhysicsOffsetY = CrackCreateGoldenConfig.ColOutsideOverlapPix * scale.Y;

                // 初始化拍照偏移
                int pxOffsetX = 0;
                int pxOffsetY = 0;
                int pxUseImgWidth = 0;
                int pxUseImgHeight = 0;

                // 小Die时，移到相机中间拍照，降低畸变的影响
                if (colNum == 1 && rowNum == 1)
                {
                    pxUseImgWidth = (int)(Math.Ceiling(stepCol / scale.X) + CrackCreateGoldenConfig.RowOutsideOverlapPix * 2);
                    pxUseImgHeight = (int)(Math.Ceiling(stepRow / scale.Y) + CrackCreateGoldenConfig.ColOutsideOverlapPix * 2);

                    pxOffsetX = (int)(-(imageSize.Width - pxUseImgWidth) / 2);
                    pxOffsetY = (int)((imageSize.Height - pxUseImgHeight) / 2);
                }

                // ==================== 7. 创建数据队列和消费者任务 ====================
                ConcurrentQueue<TrainData> trainDatas = new ConcurrentQueue<TrainData>();
                int totalSiteCount = dieList.Count * rowNum * colNum;
                int processedCount = 0;

                Task consumerTask = Task.Run(() =>
                {
                    while (processedCount < totalSiteCount)
                    {
                        if (token.IsCancellationRequested) break;

                        if (trainDatas.TryDequeue(out TrainData data))
                        {
                            try
                            {
                                LogService.Instance.Info($"传图给算法: offsetX={data.offsetX}, offsetY={data.offsetY}", LogSource);
                                var jZMat = FrameData.HImageToJZMat(data.himage);
                                GoldenTemplate.GenerateVecForLargeGoldenDie(gt, data.offsetX, data.offsetY, "", jZMat);
                                processedCount++;
                                data.himage?.Dispose();
                            }
                            catch (Exception ex)
                            {
                                LogService.Instance.Error($"算法处理异常: {ex.Message}", LogSource);
                            }

                        }
                        else
                        {
                            Thread.Sleep(10);
                        }
                    }
                }, token);

                // ==================== 8. 生产者：遍历Die拍照 ====================
                // 获取模板信息用于验证
                DieCrackData dieCrackData = GetCurrentDieCrackData(dieIndex);
                if (!ValidateDieTemplates(dieCrackData, dieIndex))
                {
                    return false;
                }

                int trainDieIdx = 0;
                foreach (var die in dieList)
                {
                    if (token.IsCancellationRequested)
                    {
                        LogService.Instance.Warn("训练任务已取消", LogSource);
                        return false;
                    }

                    LogService.Instance.Info($"正在处理训练样本 {trainDieIdx + 1}/{dieList.Count}...", LogSource);

                    // 获取Die左上角精确位置（通过模板匹配）
                    Position2D? dieLeftTopPos = GetDieCornerPos(
                        die.CrackSelectDieData,
                        die.CrackSelectDieData.BelongUnitStagePos,
                        SelectDieCorner.LeftTop,
                        die.CrackSelectDieData.DieSize,SelectedCamera,SelectLens);

                    if (dieLeftTopPos == null)
                    {
                        LogService.Instance.Error($"训练样本{trainDieIdx + 1} 获取左上角位置失败", LogSource);
                        return false;
                    }

                    double dieStartX = dieLeftTopPos.X;
                    double dieStartY = dieLeftTopPos.Y;

                    // 遍历每个Site
                    for (int rowIndex = 0; rowIndex < rowNum; rowIndex++)
                    {
                        // 蛇形扫描方向
                        bool forwardDirection = (rowIndex % 2 == 0);

                        for (int c = 0; c < colNum; c++)
                        {
                            if (token.IsCancellationRequested)
                            {
                                LogService.Instance.Warn("训练任务已取消", LogSource);
                                return false;
                            }

                            int colIndex = forwardDirection ? c : (colNum - 1 - c);

                            // 计算Stage Y位置
                            double stagePosY;
                            if (rowIndex == 0)
                            {
                                stagePosY = dieStartY + outsidePhysicsOffsetY;
                            }
                            else
                            {
                                stagePosY = dieStartY - rowIndex * stepRow;
                            }
                            stagePosY += pxOffsetY * scale.Y;

                            // 计算Stage X位置
                            double stagePosX;
                            if (colIndex == 0)
                            {
                                stagePosX = dieStartX - outsidePhysicsOffsetX;
                            }
                            else
                            {
                                stagePosX = dieStartX + colIndex * stepCol;
                            }
                            stagePosX += pxOffsetX * scale.X;

                            // 移动并拍照
                            HImage siteImage = MoveAndCapture(new Position2D(stagePosX, stagePosY));
                            if (siteImage == null)
                            {
                                LogService.Instance.Error($"样本{trainDieIdx + 1} Site[{rowIndex},{colIndex}] 拍照失败", LogSource);
                                return false;
                            }

                            // 小Die裁剪图像
                            if (pxOffsetX != 0 || pxOffsetY != 0)
                            {
                                try
                                {
                                    HImage croppedImage = siteImage.CropRectangle1(
                                        Math.Abs(pxOffsetY),
                                        Math.Abs(pxOffsetX),
                                        Math.Abs(pxOffsetY) + pxUseImgHeight - 1,
                                        Math.Abs(pxOffsetX) + pxUseImgWidth - 1);
                                    siteImage.Dispose();
                                    siteImage = croppedImage;
                                }
                                catch (Exception ex)
                                {
                                    LogService.Instance.Error($"图像裁剪失败: {ex.Message}", LogSource);
                                }
                            }

                            // 保存调试图像（如果启用）
                            if (IsSaveImageEnable)
                            {
                                SaveSiteImage(siteImage, trainDieIdx, rowIndex, colIndex);
                            }

                            // 获取Site在拼接图上的位置
                            var siteMap = CrackCreateGoldenConfig.SiteMapList[dieIndex]
                                .FirstOrDefault(s => s.Row == rowIndex && s.Col == colIndex);

                            if (siteMap == null)
                            {
                                LogService.Instance.Error($"未找到Site[{rowIndex},{colIndex}]的位置信息", LogSource);
                                siteImage.Dispose();
                                return false;
                            }

                            // 入队
                            TrainData trainData = new TrainData(siteMap.StitchImgX, siteMap.StitchImgY, siteImage);
                            trainDatas.Enqueue(trainData);

                            siteImage.Dispose(); // TrainData构造函数已复制图像
                        }
                    }

                    // 更新进度
                    trainDieIdx++;
                    Application.Current?.Dispatcher?.Invoke(() =>
                    {
                        TrainValue = trainDieIdx;
                        foreach (var site in CrackCreateGoldenConfig.SiteMapList[dieIndex])
                        {
                            site.TrainCount = trainDieIdx;
                        }
                    });
                }

                // ==================== 9. 等待消费者完成 ====================
                int timeoutMs = 2000 * dieList.Count * rowNum * colNum;
                bool completed = consumerTask.Wait(timeoutMs);

                if (!completed)
                {
                    LogService.Instance.Error("训练模板超时！", LogSource);
                    return false;
                }

                if (token.IsCancellationRequested)
                {
                    return false;
                }

                // ==================== 10. 生成黄金模板 ====================
                JZMat goldenDieJz = GoldenTemplate.GoldenTemplate_GenerateLargeGoldenDie(gt);

                if (goldenDieJz.RawData == IntPtr.Zero)
                {
                    LogService.Instance.Error("生成黄金模板失败", LogSource);
                    return false;
                }

                resultImage = FrameData.JZMatToHImage(goldenDieJz);

                // 保存黄金模板
                SaveGoldDieImage(resultImage, dieIndex, 0, 0);

                // 添加到列表
                TrainGoldenConfig.GoldDieImages.Add(resultImage);

                LogService.Instance.Info($"Die{dieIndex + 1} 黄金模板生成成功", LogSource);
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"训练异常: {ex.Message}\n{ex.StackTrace}", LogSource);
                return false;
            }
            finally
            {
                if (gt != IntPtr.Zero)
                {
                    GoldenTemplate.GoldenTemplate_Delete(gt);
                }
            }
        }

        /// <summary>
        /// 多模板训练
        /// </summary>
        private async Task RunMultiTemplateTrainAsync(List<DieInfo> dieList, int dieIndex)
        {
            // 多模板训练：为每个矩阵位置生成一个模板
            for (int row = 0; row < MultiTrainningRowCount; row++)
            {
                for (int col = 0; col < MultiTrainningColCount; col++)
                {
                    if (trainCancellationTokenSource.Token.IsCancellationRequested)
                    {
                        return;
                    }

                    LogService.Instance.Info($"开始训练模板 Die{dieIndex + 1} [{row + 1},{col + 1}]...", LogSource);

                    // 筛选当前矩阵位置的训练Die
                    var filteredList = FilterTrainDieListForMatrix(dieList, row, col);

                    if (filteredList.Count < DieMininumNumber)
                    {
                        LogService.Instance.Warn($"模板[{row + 1},{col + 1}] 训练样本不足，跳过", LogSource);
                        continue;
                    }

                    // 训练单个模板
                    bool success = await Task.Run(() =>
                        RunSingleTemplateTrain(filteredList, dieIndex, out HImage templateImage));

                    if (success && TrainGoldenConfig.GoldDieImages.Count > 0)
                    {
                        var lastImage = TrainGoldenConfig.GoldDieImages.Last();
                        TrainGoldenConfig.GoldDieImageList.Add(new Tuple<int, int, HImage>(row + 1, col + 1, lastImage));
                    }
                }
            }

            // 显示第一个模板
            if (TrainGoldenConfig.GoldDieImageList.Count > 0)
            {
                CurrentgoldDieImage = TrainGoldenConfig.GoldDieImageList[0].Item3;
                CurGoldenIndex = 0;
                CurrentFrameData = FrameData.FromHObject(CurrentgoldDieImage);
                LogService.Instance.Info($"Die{dieIndex + 1} 多模板训练完成，共生成 {TrainGoldenConfig.GoldDieImageList.Count} 个模板", LogSource);
            }
        }

        /// <summary>
        /// 为矩阵位置筛选训练Die
        /// </summary>
        private List<DieInfo> FilterTrainDieListForMatrix(List<DieInfo> allDieList, int matrixRow, int matrixCol)
        {
            // 根据矩阵位置筛选对应的Die
            // 这里可以根据实际业务逻辑来实现筛选
            // 简化实现：返回所有Die
            return allDieList;
        }
        #endregion


        #region 辅助方法
        /// <summary>
        /// 切换黄金模板（多模板时）
        /// </summary>
        [RelayCommand]
        private void SwitchGoldTemplate(string direction)
        {
            if (TrainGoldenConfig.GoldDieImageList == null || TrainGoldenConfig.GoldDieImageList.Count == 0)
                return;

            if (direction == "Previous")
            {
                CurGoldenIndex = (CurGoldenIndex - 1 + TrainGoldenConfig.GoldDieImageList.Count) % TrainGoldenConfig.GoldDieImageList.Count;
            }
            else if (direction == "Next")
            {
                CurGoldenIndex = (CurGoldenIndex + 1) % TrainGoldenConfig.GoldDieImageList.Count;
            }

            CurrentgoldDieImage = TrainGoldenConfig.GoldDieImageList[CurGoldenIndex].Item3;
            CurrentFrameData = FrameData.FromHObject(CurrentgoldDieImage);
        }

        /// <summary>
        /// 切换显示不同Die的黄金模板
        /// </summary>
        [RelayCommand]
        private void SwitchDieGoldTemplate(int dieIndex)
        {
            if (TrainGoldenConfig.GoldDieImages != null && dieIndex >= 0 && dieIndex < TrainGoldenConfig.GoldDieImages.Count)
            {
                CurrentgoldDieImage = TrainGoldenConfig.GoldDieImages[dieIndex];
                CurrentFrameData = FrameData.FromHObject(CurrentgoldDieImage);
            }
        }

        /// <summary>
        /// 设置X方向模糊系数
        /// </summary>
        [RelayCommand]
        private void SetGddVagueValueX()
        {
            if (CurrentgoldDieImage == null)
            {
                LogService.Instance.Error("模板为空，请先训练！", LogSource);
                return;
            }

            if (GddVagueValueX < 1 || GddVagueValueX > 20)
            {
                LogService.Instance.Error("请输入1-20范围的模糊系数！", LogSource);
                return;
            }

            preGoldDieImage?.Dispose();
            preGoldDieImage = CurrentgoldDieImage.CopyImage();

            JZMat srcMat = FrameData.HImageToJZMat(CurrentgoldDieImage);
            GoldenTemplate.AxisXBlur(srcMat, GddVagueValueX, out JZMat newMat);
            CurrentgoldDieImage = FrameData.JZMatToHImage(newMat);
            CurrentFrameData = FrameData.FromHObject(CurrentgoldDieImage);
        }

        /// <summary>
        /// 设置Y方向模糊系数
        /// </summary>
        [RelayCommand]
        private void SetGddVagueValueY()
        {
            if (CurrentgoldDieImage == null)
            {
                LogService.Instance.Error("模板为空，请先训练！", LogSource);
                return;
            }

            if (GddVagueValueY < 1 || GddVagueValueY > 20)
            {
                LogService.Instance.Error("请输入1-20范围的模糊系数！", LogSource);
                return;
            }

            preGoldDieImage?.Dispose();
            preGoldDieImage = CurrentgoldDieImage.CopyImage();

            JZMat srcMat = FrameData.HImageToJZMat(CurrentgoldDieImage);
            GoldenTemplate.AxisYBlur(srcMat, GddVagueValueY, out JZMat newMat);
            CurrentgoldDieImage = FrameData.JZMatToHImage(newMat);
            CurrentFrameData = FrameData.FromHObject(CurrentgoldDieImage);
        }

        /// <summary>
        /// 撤销上次操作
        /// </summary>
        [RelayCommand]
        private void ResetGddVagueValue()
        {
            if (preGoldDieImage != null)
            {
                CurrentgoldDieImage?.Dispose();
                CurrentgoldDieImage = preGoldDieImage.CopyImage();
                CurrentFrameData = FrameData.FromHObject(CurrentgoldDieImage);
            }
        }

        /// <summary>
        /// 还原到最初
        /// </summary>
        [RelayCommand]
        private void ResetGoldTemplate()
        {
            if (string.IsNullOrEmpty(TrainGoldenConfig.GoldDieImagePath) || !File.Exists(TrainGoldenConfig.GoldDieImagePath))
            {
                LogService.Instance.Error("原始模板路径不存在，无法还原！", LogSource);
                return;
            }

            preGoldDieImage?.Dispose();
            CurrentgoldDieImage?.Dispose();

            HOperatorSet.ReadImage(out HObject hImage, TrainGoldenConfig.GoldDieImagePath);
            CurrentgoldDieImage = new HImage(hImage);
            CurrentFrameData = FrameData.FromHObject(CurrentgoldDieImage);
        }

        /// <summary>
        /// 保存黄金模板图像
        /// </summary>
        private void SaveGoldDieImage(HImage image, int dieIndex, int row, int col)
        {
            try
            {
                string directory = Path.Combine(CurrentRecipe.RecipeFullPath, CrackInfo.Name);
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string fileName;
                if (row == 0 && col == 0)
                {
                    fileName = $"goldenDie_Die{dieIndex}.bmp";
                }
                else
                {
                    fileName = $"goldenDie_Die{dieIndex}_Row_{row}_Col_{col}.bmp";
                }

                string fullPath = Path.Combine(directory, fileName);
                HOperatorSet.WriteImage(image, "bmp", 0, fullPath);

                LogService.Instance.Info($"黄金模板已保存: {fullPath}", LogSource);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"保存黄金模板失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 保存Site图像（调试用）
        /// </summary>
        private void SaveSiteImage(HImage image, int dieIndex, int row, int col)
        {
            try
            {
                string directory = Path.Combine(CurrentRecipe.RecipeFullPath, CrackInfo.Name, "SiteImages");
                if (!Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string fileName = $"die{dieIndex}_row{row}_col{col}.bmp";
                HOperatorSet.WriteImage(image, "bmp", 0, Path.Combine(directory, fileName));
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"保存Site图像失败: {ex.Message}", LogSource);
            }
        }

        public override void Save()
        {
        }

        public override void Load()
        {
        }
        #endregion
    }

    /// <summary>
    /// 训练数据
    /// </summary>
    public class TrainData
    {
        public int offsetX = 0;
        public int offsetY = 0;
        public HImage himage;
        public int index;

        public TrainData(int x, int y, HImage img)
        {
            offsetX = x;
            offsetY = y;
            himage = img?.CopyImage(); // 复制图像，避免原图被释放
        }
    }
}