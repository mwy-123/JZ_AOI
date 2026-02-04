using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Emgu.CV.Dnn;
using HalconDotNet;
using JZNB.AOI.Algo;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.RecipeModel.Crack;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Xml.Serialization;

namespace JZNB.AOI.Recipe.Crack.ViewModel
{
    public partial class CrackEditViewModel
    {
        #region 参数
        private bool enableMoveSelectUnit;
        /// <summary>
        /// 是否启用 选择Die 则移动到对于的位置
        /// </summary>
        public bool EnableMoveSelectUnit
        {
            get { return enableMoveSelectUnit; }
            set { enableMoveSelectUnit = value; OnPropertyChanged(); }
        }


        /// <summary>
        /// 拼接后的Die大图列表（每个Die一张）
        /// </summary>
        [XmlIgnore]
        [ObservableProperty]
        private ObservableCollection<HImage> dieStitchImageList = new();

        /// <summary>
        /// 当前显示的Die拼接图
        /// </summary>
        [XmlIgnore]
        [ObservableProperty]
        private HImage currentDieStitchImage;

        /// <summary>
        /// 是否使用算法拼接
        /// false: 使用硬拼接（小Die或选择了硬拼接）
        /// true: 使用算法库拼接（大Die且选择了算法拼接）
        /// </summary>
        private bool useAlgStitch = false;

        private UnitInfo selectUnit;
        /// <summary>
        /// 当前选择的unit
        /// </summary>
        public UnitInfo SelectUnit
        {
            get { return selectUnit; }
            set { selectUnit = value; OnPropertyChanged(); }
        }

        /// <summary>
        /// 当前选中的Die索引
        /// </summary>
        [ObservableProperty]
        private int selectedDieIndex = 0;

        /// <summary>
        /// 当前选择的扫描模式
        /// </summary>
        [ObservableProperty]
        private ScanPatternType selectedScanPattern = ScanPatternType.RowByRow;


        /// <summary>
        /// 水平方向外侧重叠像素（Die边缘部分）
        /// </summary>
        [ObservableProperty]
        private int rowOutsideOverlapPix;


        /// <summary>
        /// 水平方向内侧重叠像素（Site之间）
        /// </summary>
        [ObservableProperty]
        private int rowInsideOverlapPix;

        /// <summary>
        /// 垂直方向外侧重叠像素
        /// </summary>
        [ObservableProperty]
        private int colOutsideOverlapPix;

        /// <summary>
        /// 垂直方向内侧重叠像素
        /// </summary>
        [ObservableProperty]
        private int colInsideOverlapPix;


        private StitchSiteType selectedStitchType;
        /// <summary>
        /// 当前选择的拼接方式
        /// </summary>
        public StitchSiteType SelectedStitchType
        {
            get { return selectedStitchType; }
            set
            {
                if (selectedStitchType != value)
                {
                    selectedStitchType = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>
        /// 用于UI Grid显示的扁平化Site列表（当前Die的所有Site）
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<SiteMap> currentDieSites = new();


        /// <summary>
        /// 划分的Site信息集合（每个Site包含位置、图像等信息）
        /// 一个Unit里面   可能会有多个Die，多个Die里面又会有多个Site
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<ObservableCollection<SiteMap>> siteMapList = new();

        /// <summary>
        /// 对位标记区域列表
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<CrackPosMark> dieMarkList = new();

        /// <summary>
        /// 当前对位区域标记选择的项
        /// </summary>
        [ObservableProperty]
        private CrackPosMark currentSelectDieMark = new();


        private bool showSiteRegion;
        /// <summary>
        /// 是否显示Site区域
        /// </summary>
        public bool ShowSiteRegion
        {
            get { return showSiteRegion; }
            set
            {
                showSiteRegion = value;
                OnPropertyChanged();
                DrawAllRegions();
            }
        }

        private bool showMarkRegion;
        /// <summary>
        /// 是否显示对位区域
        /// </summary>
        public bool ShowMarkRegion
        {
            get { return showMarkRegion; }
            set
            {
                showMarkRegion = value;
                OnPropertyChanged();
                DrawAllRegions();
            }
        }

        private SiteMap selectSiteMap;
        /// <summary>
        /// 当前选择的Site
        /// </summary>
        public SiteMap SelectSiteMap
        {
            get { return selectSiteMap; }
            set { selectSiteMap = value; OnPropertyChanged(); }
        }

        #endregion


        #region 命令
        [RelayCommand]
        public async Task InitDetectionArea()
        {
            try
            {
                // ==================== 1. 参数验证 ====================
                if (!ValidateInitParameters())
                {
                    return;
                }

                // ==================== 2. 清空之前的数据 ====================
                SiteMapList.Clear();
                CurrentDieSites.Clear();
                DieStitchImageList.Clear();

                // ==================== 3. 获取基础参数 ====================
                double pixelSizeX = SelectLens.PixelSizeCaliResult.PixelSizeX;
                double pixelSizeY = SelectLens.PixelSizeCaliResult.PixelSizeY;
                double cameraWidth = SelectedCamera.Config.Width;
                double cameraHeight = SelectedCamera.Config.Height;

                int dieIndex = 0;

                // ==================== 4. 遍历每个 Die ====================
                foreach (var die in SelectUnit.DieInfos)
                {
                    LogService.Instance.Info($"开始处理 Die{dieIndex + 1}...", LogSource);

                    DieCrackData currentDieCrackData = GetCurrentDieCrackData(die);

                    // 检查是否有模板
                    if (!ValidateDieTemplates(currentDieCrackData, dieIndex))
                    {
                        dieIndex++;
                        continue;
                    }

                    // ========== 4.1 获取 Die 实际角点位置 ==========
                    var actualLeftTop = GetDieCornerPosition(
                        currentDieCrackData,
                        currentDieCrackData.LeftTopMarkPos,
                        SelectDieCorner.LeftTop,
                        currentDieCrackData.DieSize);

                    if (actualLeftTop == null)
                    {
                        LogService.Instance.Error($"Die{dieIndex + 1} 获取左上角位置失败", LogSource);
                        dieIndex++;
                        continue;
                    }

                    var actualRightDown = GetDieCornerPosition(
                        currentDieCrackData,
                        currentDieCrackData.RightDownMarkPos,
                        SelectDieCorner.RightDown,
                        currentDieCrackData.DieSize);

                    if (actualRightDown == null)
                    {
                        LogService.Instance.Error($"Die{dieIndex + 1} 获取右下角位置失败", LogSource);
                        dieIndex++;
                        continue;
                    }

                    // 更新位置信息
                    currentDieCrackData.LeftTopMarkPos = actualLeftTop;
                    currentDieCrackData.RightDownMarkPos = actualRightDown;

                    // ========== 4.2 计算 Die 实际宽高 ==========
                    double phyDieWidth = Math.Abs(actualRightDown.X - actualLeftTop.X);
                    double phyDieHeight = Math.Abs(actualRightDown.Y - actualLeftTop.Y);

                    // ========== 4.3 计算 Site 网格参数 ==========
                    CalculateSiteGridParameters(
                        phyDieWidth, phyDieHeight,
                        cameraWidth, cameraHeight,
                        pixelSizeX, pixelSizeY,
                        out int calcColNum, out int calcRowNum,
                        out double calcStepCol, out double calcStepRow,
                        out int pxUseImgWidth, out int pxUseImgHeight,
                        out int stitchImgWidth, out int stitchImgHeight);

                    // 更新属性
                    CrackInfo.ColNums[dieIndex] = calcColNum;
                    CrackInfo.RowNums[dieIndex] = calcRowNum;
                    CrackInfo.StepCols[dieIndex] = calcStepCol;
                    CrackInfo.StepRows[dieIndex] = calcStepRow;

                    // ========== 4.4 判断拼接方式 ==========
                    DetermineStitchMethod(calcRowNum, calcColNum);

                    // ========== 4.5 执行扫描拍照和拼接 ==========
                    var dieSiteList = await RunStitchWithOverlap(
                        dieIndex,
                        actualLeftTop,
                        calcRowNum, calcColNum,
                        calcStepRow, calcStepCol,
                        pixelSizeX, pixelSizeY,
                        pxUseImgWidth, pxUseImgHeight,
                        stitchImgWidth, stitchImgHeight,
                        cameraWidth, cameraHeight);

                    if (dieSiteList != null && dieSiteList.Count > 0)
                    {
                        SiteMapList.Add(dieSiteList);
                        LogService.Instance.Info(
                            $"Die{dieIndex + 1}: 行数={calcRowNum}, 列数={calcColNum}, " +
                            $"步距X={calcStepCol:F4}mm, 步距Y={calcStepRow:F4}mm, " +
                            $"拼接图尺寸={stitchImgWidth}x{stitchImgHeight}px", LogSource);
                    }
                    else
                    {
                        LogService.Instance.Error($"Die{dieIndex + 1} 扫描拼接失败", LogSource);
                    }

                    dieIndex++;
                }

                // ==================== 5. 更新UI显示 ====================
                if (SiteMapList.Count > 0)
                {
                    UpdateDisplaySiteList(0);

                    // 显示第一个Die的拼接图
                    if (DieStitchImageList.Count > 0)
                    {
                        CurrentDieStitchImage = DieStitchImageList[0];
                    }
                }

                LogService.Instance.Info(
                    $"检测区域初始化完成，共 {SiteMapList.Count} 个 Die，" +
                    $"每个 Die 包含 {CrackInfo.RowNums[dieIndex]}x{CrackInfo.ColNums[dieIndex]} = {CrackInfo.RowNums[dieIndex] * CrackInfo.ColNums[dieIndex]} 个 Site", LogSource);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"初始化检测区域异常: {ex.Message}\n{ex.StackTrace}", LogSource);
            }
        }


        [RelayCommand]
        public void ViewDetectionArea()
        {
            if (SelectedDieIndex == null)
            {
                LogService.Instance.Error($"未选择Unit里面哪一个Die", LogSource);
                return;
            }
            if (DieStitchImageList.Count <= 0 || DieStitchImageList[SelectedDieIndex] == null)
            {
                LogService.Instance.Error($"没有生成对应的DieMap图", LogSource);
                return;
            }


            CurrentDieStitchImage = DieStitchImageList[SelectedDieIndex];
            CurrentFrameData = FrameData.FromHObject(CurrentDieStitchImage);
        }


        [RelayCommand]
        public void ActivateAll()
        {
            foreach (var site in CurrentDieSites)
            {
                site.IsActivate = true;
            }
        }

        [RelayCommand]
        public void CancelAll()
        {
            foreach (var site in CurrentDieSites)
            {
                site.IsActivate = false;
            }
        }

        [RelayCommand]
        public void AddDieMark()
        {
            if (CurrentRecipe == null || this.CurrentDieStitchImage == null)
            {
                LogService.Instance.Error($"请先初始化检测区域！", LogSource);
                return;
            }

            ShowMarkRegion = true;

            CrackPosMark newMark = new();
            string markName = $"{newMark.CrackPosMarkType.ToString()}{DieMarkList.Count}";
            newMark.MarkRegionInFov = CreateRectangleROI(markName);
            DieMarkList.Add(newMark);
        }

        [RelayCommand]
        public void DeleteDieMark()
        {
            if (CurrentSelectDieMark == null)
            {
                LogService.Instance.Error($"请先选中一项再点击删除", LogSource);
                return;
            }

            CurrentSelectDieMark.MarkRegionInFov?.Dispose();
            DieMarkList.Remove(CurrentSelectDieMark);
        }

        [RelayCommand]
        public void CreateThreshold()
        {
            if (DieMarkList == null || DieMarkList.Count == 0)
            {
                LogService.Instance.Error("请先进行标记！");
                return;
            }

            HTuple width = new HTuple(), height = new HTuple();

            try
            {
                List<HObject> validRegions = new List<HObject>();

                foreach (var mark in DieMarkList)
                {
                    if (mark.MarkRegionInFov?.Region != null && mark.MarkRegionInFov.Region.IsInitialized())
                    {
                        validRegions.Add(mark.MarkRegionInFov.Region);
                    }
                }

                if (validRegions.Count == 0)
                {
                    LogService.Instance.Error("没有有效的标记区域！");
                    return;
                }

                CurrentDieStitchImage.GetImageSize(out width, out height);

                using (HImage maskImage = UpdateBinaryImgHalcon(width, height, validRegions))
                {

                    if (maskImage == null)
                    {
                        LogService.Instance.Error("生成掩膜图像失败！");
                        return;
                    }

                    // 5. 保存图像
                    // 获取索引，如果不存在返回 -1
                    int imageindex = DieStitchImageList.IndexOf(CurrentDieStitchImage);

                    if (imageindex < 0)
                    {
                        LogService.Instance.Error("未找到当前Die大图在列表中的索引，保存失败！");
                        return;
                    }

                    CrackInfo.DieMarkPosImagePath = Path.Combine(CurrentRecipe.RecipeFullPath, CrackInfo.Name, $"DieMarkPosImage{imageindex}.bmp");

                    string directory = Path.GetDirectoryName(CrackInfo.DieMarkPosImagePath);
                    if (!Directory.Exists(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    HOperatorSet.WriteImage(maskImage, "bmp", 0, CrackInfo.DieMarkPosImagePath);
                }

                ViewThreshold();
                return;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"创建二值化图失败: {ex.Message}", LogSource);
                return;
            }

        }

        [RelayCommand]
        public void ViewThreshold()
        {
            if (CrackInfo.DieMarkPosImagePath == "" || !File.Exists(CrackInfo.DieMarkPosImagePath))
            {
                LogService.Instance.Error($"未找到已经保存的标记区域，无法查看！", LogSource);
                return;
            }

            HObject hImage = new HObject();
            HOperatorSet.ReadImage(out hImage, CrackInfo.DieMarkPosImagePath);

            CurrentFrameData = FrameData.FromHObject(hImage);
            ShowMarkRegion = false;
            ShowSiteRegion = false;
        }
        #endregion


        #region 方法
        /// <summary>
        /// 获取Die角点的实际坐标
        /// </summary>
        /// <param name="dieCrackData"></param>
        /// <param name="corner"></param>
        /// <param name="widthOffset"></param>
        /// <param name="heightOffset"></param>
        /// <returns></returns>
        private Position2D? GetDieCornerPosition(DieCrackData dieCrackData, Position2D stagePos, SelectDieCorner corner, RectSize dieSize)
        {
            // 1. 移动到理论位置
            MoveToTheoreticalCorner(stagePos, dieCrackData.DieRelativeUnitPos, corner, dieSize);

            // 2. 获取模板参数
            var findModelParam = GetFindModelParam(dieCrackData, corner);
            if (findModelParam == null) return null;

            // 3. 执行模板匹配并获取实际坐标
            return MatchTemplateAndGetPosition(findModelParam);
        }

        /// <summary>
        /// 移动到Die角点的理论位置
        /// </summary>
        private void MoveToTheoreticalCorner(Position2D unitStagePos,
            Position2D dieRelativeUnitPos,
            SelectDieCorner selectDieCorner,
            RectSize imageSize)
        {
            switch (selectDieCorner)
            {
                case SelectDieCorner.LeftTop:
                    MotionService.AxesAbsMove2D(new Position2D(
                        x: unitStagePos.X + dieRelativeUnitPos.X - imageSize.Width / 2,
                        y: unitStagePos.Y + dieRelativeUnitPos.Y + imageSize.Height / 2));
                    break;
                case SelectDieCorner.RightDown:
                    MotionService.AxesAbsMove2D(new Position2D(
                        x: unitStagePos.X + dieRelativeUnitPos.X + imageSize.Width / 2,
                        y: unitStagePos.Y + dieRelativeUnitPos.Y - imageSize.Height / 2));
                    break;
            }

        }

        /// <summary>
        /// 获取模板参数
        /// </summary>
        private FindModelParam GetFindModelParam(DieCrackData dieCrackData, SelectDieCorner corner)
        {
            var modelParam = dieCrackData.CrackMark
                .FirstOrDefault(s => s.ModelName == corner.ToString());

            if (modelParam == null)
            {
                LogService.Instance.Error($"{corner}没有制作模板，无法获取模板数据，请先制作模板", LogSource);
            }

            return modelParam;
        }


        /// <summary>
        /// 执行模板匹配并转换为机械坐标
        /// </summary>
        private Position2D? MatchTemplateAndGetPosition(FindModelParam findModelParam)
        {
            // 抓取图像
            FrameData frameData = SelectedCamera.GrabOne();

            // 执行模板匹配
            if (!HalconService.FindShapeModel(
                frameData.ToHObject(),
                findModelParam,
                out ShapeMatchResult matchResult))
            {
                LogService.Instance.Error("模板匹配失败", LogSource);
                return null;
            }

            // 转换像素坐标到机械坐标
            Position2D currentStagePos = MotionService.GetXYStagePos();
            return HalconService.GetPixePosToStagePos(
                new Position2D(x: matchResult.Column, y: matchResult.Row),
                currentStagePos,
                findModelParam.ModelCenter,
                SelectLens.PixelSizeCaliResult.Mat2D);
        }



        /// <summary>
        /// 获取当前Die的CrackData
        /// </summary>
        private DieCrackData GetCurrentDieCrackData(DieInfo die)
        {
            int dieIndex = SelectUnit.DieInfos.IndexOf(die);
            return DieInfoList[dieIndex].CrackSelectDieData;
        }

        /// <summary>
        /// 计算 Site 网格参数
        /// </summary>
        /// <param name="phyDieWidth">Die 物理宽度</param>
        /// <param name="phyDieHeight"> Die 物理高度</param>
        /// <param name="cameraWidth">相机图像宽度</param>
        /// <param name="cameraHeight">相机图像高度</param>
        /// <param name="pixelSizeX">X方向像素当量</param>
        /// <param name="pixelSizeY">Y方向像素当量</param>
        /// <param name="colNum">列数（水平方向拍几张）</param>
        /// <param name="rowNum">行数（垂直方向拍几张）</param>
        /// <param name="stepCol">水平步距</param>
        /// <param name="stepRow">垂直步距</param>
        /// <param name="pxUseImgWidth"> 每张图实际使用的像素宽度</param>
        /// <param name="pxUseImgHeight">每张图实际使用的像素高度</param>
        /// <param name="stitchImgWidth">拼接后总图宽度</param>
        /// <param name="stitchImgHeight">拼接后总图高度</param>
        private void CalculateSiteGridParameters(double phyDieWidth, double phyDieHeight, double cameraWidth, double cameraHeight, double pixelSizeX, double pixelSizeY, out int colNum, out int rowNum, out double stepCol, out double stepRow, out int pxUseImgWidth, out int pxUseImgHeight,
            out int stitchImgWidth, out int stitchImgHeight)
        {
            //单张Site图像的物理尺寸
            double phySiteWidth, phySiteHeight;

            // 最小列数和行数
            int minColNum, minRowNum;

            // ========== 计算列方向（水平方向）==========
            // 单张图像去掉两侧外边重叠后的有效宽度
            double effectiveWidthSingle = (cameraWidth - RowOutsideOverlapPix * 2) * pixelSizeX;

            if (phyDieWidth <= effectiveWidthSingle)
            {
                // 一张图就够了
                phySiteWidth = effectiveWidthSingle;
                minColNum = 1;
            }
            else
            {
                // 需要多张图拼接，考虑内侧重叠
                phySiteWidth = (cameraWidth - RowInsideOverlapPix - RowOutsideOverlapPix) * pixelSizeX;
                minColNum = 2;
            }

            // ========== 计算行方向（垂直方向）==========
            double effectiveHeightSingle = (cameraHeight - ColOutsideOverlapPix * 2) * pixelSizeY;

            if (phyDieHeight <= effectiveHeightSingle)
            {
                phySiteHeight = effectiveHeightSingle;
                minRowNum = 1;
            }
            else
            {
                phySiteHeight = (cameraHeight - ColInsideOverlapPix - ColOutsideOverlapPix) * pixelSizeY;
                minRowNum = 2;
            }

            // ========== 计算需要的行列数 ==========
            colNum = (int)Math.Ceiling(phyDieWidth / phySiteWidth);
            colNum = Math.Max(colNum, minColNum);

            rowNum = (int)Math.Ceiling(phyDieHeight / phySiteHeight);
            rowNum = Math.Max(rowNum, minRowNum);

            // ========== 计算拍照步距 ==========
            stepCol = Math.Round(phyDieWidth / colNum, 5);
            stepRow = Math.Round(phyDieHeight / rowNum, 5);

            // ========== 计算每个 Site 使用的图像像素区域大小 ==========
            if (colNum == 1)
            {
                pxUseImgWidth = (int)Math.Ceiling(stepCol / pixelSizeX) + RowOutsideOverlapPix * 2;
            }
            else
            {
                pxUseImgWidth = (int)Math.Ceiling(stepCol / pixelSizeX) + RowInsideOverlapPix + RowOutsideOverlapPix;
            }

            if (rowNum == 1)
            {
                pxUseImgHeight = (int)Math.Ceiling(stepRow / pixelSizeY) + ColOutsideOverlapPix * 2;
            }
            else
            {
                pxUseImgHeight = (int)Math.Ceiling(stepRow / pixelSizeY) + ColInsideOverlapPix + ColOutsideOverlapPix;
            }

            // ========== 计算拼接后的整体图像大小 ==========
            stitchImgWidth = (int)Math.Ceiling(phyDieWidth / pixelSizeX) + RowOutsideOverlapPix * 2;

            // 四字节对齐
            if (stitchImgWidth % 4 != 0)
            {
                stitchImgWidth = (stitchImgWidth / 4 + 1) * 4;
            }

            stitchImgHeight = (int)Math.Ceiling(phyDieHeight / pixelSizeY) + ColOutsideOverlapPix * 2;
        }


        /// <summary>
        /// 计算 Site 在拼接图上的位置
        /// </summary>
        private void CalculateStitchPosition(
            SiteMap site, int row, int col,
            int rowNum, int colNum,
            double stepRow, double stepCol,
            double pixelSizeX, double pixelSizeY)
        {
            // X 方向（列方向）位置计算
            if (colNum == 1)
            {
                // 只有一列，居中放置
                site.StitchImgX = RowOutsideOverlapPix;
            }
            else
            {
                if (col == 0)
                {
                    // 第一列，从外侧重叠开始
                    site.StitchImgX = 0;
                }
                else
                {
                    // 后续列，根据步距计算
                    // 每个 Site 的起始位置 = 前一个 Site 的有效内容结束位置 - 内侧重叠
                    site.StitchImgX = (int)(col * stepCol / pixelSizeX);
                }
            }

            // Y 方向（行方向）位置计算
            if (rowNum == 1)
            {
                site.StitchImgY = ColOutsideOverlapPix;
            }
            else
            {
                if (row == 0)
                {
                    site.StitchImgY = 0;
                }
                else
                {
                    site.StitchImgY = (int)(row * stepRow / pixelSizeY);
                }
            }
        }


        /// <summary>
        /// 创建 Site 的 FOV 区域（Halcon Region）
        /// </summary>
        private void CreateSiteRegionFOV(SiteMap site, int pxUseImgWidth, int pxUseImgHeight)
        {
            try
            {
                HObject regionFOV;
                HOperatorSet.GenRectangle1(out regionFOV,
                    site.StitchImgY,                         // Row1
                    site.StitchImgX,                         // Col1
                    site.StitchImgY + pxUseImgHeight - 1,   // Row2
                    site.StitchImgX + pxUseImgWidth - 1);   // Col2

                site.RegionFOV = regionFOV;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"创建Site FOV区域失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 更新显示的 Site 列表（用于UI绑定）
        /// </summary>
        private void UpdateDisplaySiteList(int dieIndex)
        {
            CurrentDieSites.Clear();

            if (dieIndex >= 0 && dieIndex < SiteMapList.Count)
            {
                SelectedDieIndex = dieIndex;

                foreach (var site in SiteMapList[dieIndex])
                {
                    CurrentDieSites.Add(site);
                }

                // 更新 Grid 尺寸
                if (SiteMapList[dieIndex].Count > 0)
                {
                    //RowNum = SiteMapList[dieIndex].Max(s => s.Row) + 1;
                    //ColNum = SiteMapList[dieIndex].Max(s => s.Col) + 1;
                }
            }
        }


        /// <summary>
        /// 切换显示不同 Die 的 Site
        /// </summary>
        public void SwitchDieDisplay(int dieIndex)
        {
            if (dieIndex >= 0 && dieIndex < SiteMapList.Count)
            {
                UpdateDisplaySiteList(dieIndex);
            }
        }

        /// <summary>
        /// 执行扫描拍照和图像拼接
        /// </summary>
        /// <param name="dieIndex"></param>
        /// <param name="dieLeftTop"></param>
        /// <param name="rowNum"></param>
        /// <param name="colNum"></param>
        /// <param name="stepRow"></param>
        /// <param name="stepCol"></param>
        /// <param name="pixelSizeX"></param>
        /// <param name="pixelSizeY"></param>
        /// <param name="pxUseImgWidth"></param>
        /// <param name="pxUseImgHeight"></param>
        /// <param name="stitchImgWidth"></param>
        /// <param name="stitchImgHeight"></param>
        /// <param name="cameraWidth"></param>
        /// <param name="cameraHeight"></param>
        /// <returns></returns>
        private async Task<ObservableCollection<SiteMap>> RunStitchWithOverlap(
            int dieIndex,
            Position2D dieLeftTop,
            int rowNum, int colNum,
            double stepRow, double stepCol,
            double pixelSizeX, double pixelSizeY,
            int pxUseImgWidth, int pxUseImgHeight,
            int stitchImgWidth, int stitchImgHeight,
            double cameraWidth, double cameraHeight)
        {
            var siteList = new ObservableCollection<SiteMap>();

            try
            {
                // ========== 1. 计算外侧物理偏移 ==========
                double outsidePhysicsOffsetX = RowOutsideOverlapPix * pixelSizeX;
                double outsidePhysicsOffsetY = ColOutsideOverlapPix * pixelSizeY;

                // ========== 2. 算法拼接需要检查内侧重叠像素 ==========
                if (useAlgStitch)
                {
                    if (RowInsideOverlapPix < 100 || ColInsideOverlapPix < 100)
                    {
                        LogService.Instance.Error("算法拼接需要内侧重叠像素至少100", LogSource);
                        return null;
                    }
                }

                // ========== 3. 小Die特殊处理：移到相机中间拍照，降低畸变影响 ==========
                double pxOffsetX = 0;
                double pxOffsetY = 0;
                if (colNum == 1 && rowNum == 1)
                {
                    pxOffsetX = -(cameraWidth - pxUseImgWidth) / 2;
                    pxOffsetY = (cameraHeight - pxUseImgHeight) / 2;
                }

                // ========== 4. 根据扫描模式确定遍历顺序 ==========
                bool isSnakePattern = (SelectedScanPattern == ScanPatternType.Snake);

                // ========== 5. 遍历拍照 ==========
                for (int rowIndex = 0; rowIndex < rowNum; rowIndex++)
                {
                    // Snake模式下奇数行反向遍历
                    bool reverseCol = isSnakePattern && (rowIndex % 2 == 1);

                    for (int c = 0; c < colNum; c++)
                    {
                        int colIndex = reverseCol ? (colNum - 1 - c) : c;

                        // ===== 5.1 计算移动位置 =====
                        double stagePosX = CalculateStagePosX(
                            dieLeftTop.X, colIndex, stepCol,
                            outsidePhysicsOffsetX, pxOffsetX, pixelSizeX);

                        double stagePosY = CalculateStagePosY(
                            dieLeftTop.Y, rowIndex, stepRow,
                            outsidePhysicsOffsetY, pxOffsetY, pixelSizeY);

                        // ===== 5.2 移动并拍照 =====
                        HImage capturedImage = await MoveAndCapture(stagePosX, stagePosY);
                        if (capturedImage == null)
                        {
                            LogService.Instance.Error(
                                $"Die{dieIndex + 1} Row{rowIndex} Col{colIndex} 拍照失败", LogSource);
                            return null;
                        }

                        // ===== 5.3 裁剪图像（小Die情况） =====
                        HImage processedImage = ProcessCapturedImage(
                            capturedImage, pxOffsetX, pxOffsetY,
                            pxUseImgWidth, pxUseImgHeight);

                        // ===== 5.4 创建 SiteMap =====
                        SiteMap site = CreateSiteMapWithImage(
                            dieIndex, rowIndex, colIndex,
                            rowNum, colNum,
                            stepRow, stepCol,
                            pixelSizeX, pixelSizeY,
                            pxUseImgWidth, pxUseImgHeight,
                            processedImage);

                        siteList.Add(site);

                        LogService.Instance.Info(
                            $"Die{dieIndex + 1} [{rowIndex},{colIndex}] 拍照完成", LogSource);
                    }
                }

                // ========== 6. 执行图像拼接 ==========
                HImage stitchedImage = await StitchImages(
                    siteList, stitchImgWidth, stitchImgHeight);

                if (stitchedImage != null)
                {
                    DieStitchImageList.Add(stitchedImage);
                    LogService.Instance.Info($"Die{dieIndex + 1} 拼接完成", LogSource);
                }
                else
                {
                    LogService.Instance.Error($"Die{dieIndex + 1} 拼接失败", LogSource);
                }

                return siteList;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"扫描拼接异常: {ex.Message}\n{ex.StackTrace}", LogSource);
                return null;
            }
        }


        /// <summary>
        /// 计算X方向（水平）的Stage位置
        /// </summary>
        private double CalculateStagePosX(
            double dieStartX, int colIndex, double stepCol,
            double outsidePhysicsOffsetX, double pxOffsetX, double pixelSizeX)
        {
            double stagePosX;

            if (colIndex == 0)
            {
                // 第一列特殊处理：从Die左边缘往左偏移外侧重叠距离
                stagePosX = dieStartX - outsidePhysicsOffsetX;
            }
            else
            {
                // 后续列按步距累加
                stagePosX = dieStartX + colIndex * stepCol;
            }

            // 加上小Die的偏移补偿
            stagePosX = stagePosX + pxOffsetX * pixelSizeX;

            return stagePosX;
        }

        /// <summary>
        /// 计算Y方向（垂直）的Stage位置
        /// </summary>
        private double CalculateStagePosY(
            double dieStartY, int rowIndex, double stepRow,
            double outsidePhysicsOffsetY, double pxOffsetY, double pixelSizeY)
        {
            double stagePosY;

            if (rowIndex == 0)
            {
                // 第一行特殊处理：从Die上边缘往上偏移外侧重叠距离
                stagePosY = dieStartY + outsidePhysicsOffsetY;
            }
            else
            {
                // 后续行按步距递减（Y轴向下为负）
                stagePosY = dieStartY - rowIndex * stepRow;
            }

            // 加上小Die的偏移补偿
            stagePosY = stagePosY + pxOffsetY * pixelSizeY;

            return stagePosY;
        }

        /// <summary>
        /// 移动到指定位置并拍照
        /// </summary>
        private async Task<HImage> MoveAndCapture(double x, double y)
        {
            try
            {
                // 移动到目标位置
                bool moveResult = await Task.Run(() =>
                {
                    return MotionService.AxesAbsMove2D(new Position2D(x, y));
                });

                if (!moveResult)
                {
                    LogService.Instance.Error($"移动到位置 ({x:F4}, {y:F4}) 失败", LogSource);
                    return null;
                }

                // 等待稳定（可根据实际情况调整）
                await Task.Delay(50);

                // 拍照
                FrameData frameData = SelectedCamera.GrabOne();
                if (frameData == null)
                {
                    LogService.Instance.Error("拍照失败，未获取到图像", LogSource);
                    return null;
                }

                // 转换为HImage
                HImage image = frameData.ToHImage();
                return image;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"移动拍照异常: {ex.Message}", LogSource);
                return null;
            }
        }


        private HImage MoveAndCapture(Position2D stagePos)
        {
            try
            {
                MotionService.AxesAbsMove2D(stagePos);

                Thread.Sleep(20);
                // 拍照
                FrameData frameData = SelectedCamera.GrabOne();
                if (frameData == null)
                {
                    LogService.Instance.Error("拍照失败，未获取到图像", LogSource);
                    return null;
                }

                // 转换为HImage
                HImage image = frameData.ToHImage();
                return image;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"移动拍照异常: {ex.Message}", LogSource);
                return null;
            }
        }


        /// <summary>
        /// 处理拍摄的图像（裁剪）
        /// </summary>
        private HImage ProcessCapturedImage(
            HImage capturedImage,
            double pxOffsetX, double pxOffsetY,
            int pxUseImgWidth, int pxUseImgHeight)
        {
            try
            {
                // 小Die情况：从大图中间裁剪出需要的区域
                if (pxOffsetX != 0 || pxOffsetY != 0)
                {
                    double cropX = Math.Abs(pxOffsetX);
                    double cropY = Math.Abs(pxOffsetY);

                    HImage croppedImage = capturedImage.CropRectangle1(
                        cropY,                          // Row1
                        cropX,                          // Col1
                        cropY + pxUseImgHeight - 1,     // Row2
                        cropX + pxUseImgWidth - 1);     // Col2

                    // 释放原图
                    capturedImage.Dispose();
                    return croppedImage;
                }
                else
                {
                    // 大Die：直接使用原图
                    return capturedImage;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"图像裁剪异常: {ex.Message}", LogSource);
                return capturedImage;
            }
        }


        /// <summary>
        /// 创建带图像的 SiteMap
        /// </summary>
        private SiteMap CreateSiteMapWithImage(
            int dieIndex, int rowIndex, int colIndex,
            int rowNum, int colNum,
            double stepRow, double stepCol,
            double pixelSizeX, double pixelSizeY,
            int pxUseImgWidth, int pxUseImgHeight,
            HImage siteImage)
        {
            SiteMap site = new SiteMap
            {
                Row = rowIndex,
                Col = colIndex,
                IsActivate = true,
                PosInfo = $"Die{dieIndex + 1}_R{rowIndex + 1}C{colIndex + 1}",
                Color = "#4CAF50",
                TrainCount = 0,
                SiteImage = siteImage
            };

            // ========== 计算扫描时的对应位置（用于GDD对位） ==========
            int scanSiteX, scanSiteY;

            if (colIndex == 0)
            {
                scanSiteX = 0;
            }
            else
            {
                // scanSiteX = 列数 × 步距像素 + 外侧重叠 - 内侧重叠
                scanSiteX = colIndex * (int)Math.Ceiling(stepCol / pixelSizeX)
                    + RowOutsideOverlapPix - RowInsideOverlapPix;
            }

            if (rowIndex == 0)
            {
                scanSiteY = 0;
            }
            else
            {
                // scanSiteY = 行数 × 步距像素 + 外侧重叠 - 内侧重叠
                scanSiteY = rowIndex * (int)Math.Ceiling(stepRow / pixelSizeY)
                    + ColOutsideOverlapPix - ColInsideOverlapPix;
            }

            // ========== 计算在拼接图上的位置 ==========
            int stitchImgX, stitchImgY;

            if (colIndex == 0)
            {
                stitchImgX = 0;
            }
            else
            {
                // 外侧重叠 + 列数 × 步距像素
                stitchImgX = RowOutsideOverlapPix + colIndex * (int)Math.Ceiling(stepCol / pixelSizeX);
            }

            if (rowIndex == 0)
            {
                stitchImgY = 0;
            }
            else
            {
                // 外侧重叠 + 行数 × 步距像素
                stitchImgY = ColOutsideOverlapPix + rowIndex * (int)Math.Ceiling(stepRow / pixelSizeY);
            }

            site.StitchImgX = stitchImgX;
            site.StitchImgY = stitchImgY;

            // ========== 创建 FOV 区域 ==========
            CreateSiteRegionFOV(site, pxUseImgWidth, pxUseImgHeight);

            return site;
        }


        /// <summary>
        /// 执行图像拼接
        /// </summary>
        private async Task<HImage> StitchImages(
            ObservableCollection<SiteMap> siteList,
            int stitchImgWidth, int stitchImgHeight)
        {
            try
            {
                if (siteList == null || siteList.Count == 0)
                {
                    return null;
                }

                // 情况1：只有1张图，不需要拼接
                if (siteList.Count == 1)
                {
                    return siteList[0].SiteImage?.Clone() as HImage;
                }

                // 情况2：使用算法拼接
                if (useAlgStitch)
                {
                    return await StitchWithAlgorithm(siteList, stitchImgWidth, stitchImgHeight);
                }
                // 情况3：使用硬拼接
                else
                {
                    return StitchWithHalcon(siteList, stitchImgWidth, stitchImgHeight);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"图像拼接异常: {ex.Message}", LogSource);
                return null;
            }
        }

        /// <summary>
        /// 使用算法库进行拼接
        /// </summary>
        private async Task<HImage> StitchWithAlgorithm(
            ObservableCollection<SiteMap> siteList,
            int stitchImgWidth, int stitchImgHeight)
        {
            return await Task.Run(() =>
            {
                IntPtr gt = IntPtr.Zero;
                try
                {
                    // 创建黄金模板对象
                    gt = GoldenTemplate.GoldenTemplate_Create();

                    foreach (var site in siteList)
                    {
                        if (site.SiteImage == null) continue;

                        // 将 HImage 转换为算法库需要的格式
                        JZMat algImage = FrameData.HImageToJZMat(site.SiteImage);

                        // 推送图像到算法库
                        int algRtn = GoldenTemplate.GoldenTemplate_PushRoughDie(
                            gt,
                            site.StitchImgX,
                            site.StitchImgY,
                            algImage,
                            (int)SelectedStitchType);

                        if (algRtn != 0)
                        {
                            LogService.Instance.Error($"算法拼接推送图像失败，位置:[{site.Row},{site.Col}]", LogSource);
                            return null;
                        }
                    }

                    // 生成拼接结果
                    int result = GoldenTemplate.GoldenTemplate_GenerateRoughDie(
                        gt, stitchImgWidth, stitchImgHeight, out JZMat roughDie);

                    if (result != 0)
                    {
                        LogService.Instance.Error("算法生成拼接图失败", LogSource);
                        return null;
                    }

                    // 转换为 HImage
                    HImage stitchedImage = FrameData.JZMatToHImage(roughDie);

                    return stitchedImage;
                }
                finally
                {
                    if (gt != IntPtr.Zero)
                    {
                        GoldenTemplate.GoldenTemplate_Delete(gt);
                    }
                }
            });
        }

        /// <summary>
        /// 使用 Halcon 进行硬拼接
        /// </summary>
        private HImage StitchWithHalcon(
            ObservableCollection<SiteMap> siteList,
            int stitchImgWidth, int stitchImgHeight)
        {
            HObject ho_TempImages = null;
            HObject ho_StitchedImage = null;

            try
            {
                if (siteList == null || siteList.Count == 0)
                {
                    return null;
                }

                // 只有一张图直接返回
                if (siteList.Count == 1 && siteList[0].SiteImage != null)
                {
                    return siteList[0].SiteImage.CopyImage();
                }

                // 初始化空对象
                HOperatorSet.GenEmptyObj(out ho_TempImages);

                // 收集所有图像和偏移量
                HTuple hv_OffsetRow = new HTuple();
                HTuple hv_OffsetCol = new HTuple();
                HTuple hv_Row1 = new HTuple();
                HTuple hv_Col1 = new HTuple();
                HTuple hv_Row2 = new HTuple();
                HTuple hv_Col2 = new HTuple();

                int validCount = 0;
                foreach (var site in siteList)
                {
                    if (site.SiteImage == null)
                    {
                        LogService.Instance.Warn($"Site [{site.Row},{site.Col}] 图像为空，跳过", LogSource);
                        continue;
                    }

                    // 合并图像
                    HOperatorSet.ConcatObj(ho_TempImages, site.SiteImage, out ho_TempImages);

                    // 记录偏移量
                    hv_OffsetRow = hv_OffsetRow.TupleConcat(site.StitchImgY);
                    hv_OffsetCol = hv_OffsetCol.TupleConcat(site.StitchImgX);

                    // -1 表示使用整个图像，不裁剪
                    hv_Row1 = hv_Row1.TupleConcat(-1);
                    hv_Col1 = hv_Col1.TupleConcat(-1);
                    hv_Row2 = hv_Row2.TupleConcat(-1);
                    hv_Col2 = hv_Col2.TupleConcat(-1);

                    validCount++;
                }

                if (validCount == 0)
                {
                    LogService.Instance.Error("没有有效的图像用于拼接", LogSource);
                    return null;
                }

                // 执行 TileImagesOffset 拼接
                HOperatorSet.TileImagesOffset(
                    ho_TempImages,          // 输入：图像数组
                    out ho_StitchedImage,   // 输出：拼接后的图像
                    hv_OffsetRow,           // 每张图的Y偏移
                    hv_OffsetCol,           // 每张图的X偏移
                    hv_Row1,                // 裁剪起始行（-1表示不裁剪）
                    hv_Col1,                // 裁剪起始列
                    hv_Row2,                // 裁剪结束行
                    hv_Col2,                // 裁剪结束列
                    stitchImgWidth,         // 输出图像宽度
                    stitchImgHeight);       // 输出图像高度

                LogService.Instance.Info(
                    $"拼接完成：{validCount}张图 → {stitchImgWidth}x{stitchImgHeight}", LogSource);

                return new HImage(ho_StitchedImage);
            }
            catch (HalconException hex)
            {
                LogService.Instance.Error($"Halcon拼接异常: {hex.GetErrorCode()} - {hex.GetErrorMessage()}", LogSource);
                return null;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"拼接异常: {ex.Message}", LogSource);
                return null;
            }
            finally
            {
                ho_TempImages?.Dispose();
                // 注意：ho_StitchedImage 不释放，已经被 HImage 引用
            }
        }

        /// <summary>
        /// 验证初始化参数
        /// </summary>
        private bool ValidateInitParameters()
        {
            if (SelectUnit == null)
            {
                LogService.Instance.Error("未选择检测的Unit", LogSource);
                return false;
            }

            if (SelectUnit.DieInfos == null || SelectUnit.DieInfos.Count == 0)
            {
                LogService.Instance.Error("Unit中没有Die信息", LogSource);
                return false;
            }

            if (SelectLens?.PixelSizeCaliResult?.PixelSizeX == null ||
                SelectLens?.PixelSizeCaliResult?.PixelSizeY == null ||
                SelectLens.PixelSizeCaliResult.PixelSizeX <= 0 ||
                SelectLens.PixelSizeCaliResult.PixelSizeY <= 0)
            {
                LogService.Instance.Error("当前镜头未进行九点标定或标定数据无效", LogSource);
                return false;
            }

            if (SelectLens.Magnification != Magnification.Lens_10X)
            {
                LogService.Instance.Error("当前选择的镜头不是该相机的高倍镜，请确认是否无误", LogSource);
                return false;
            }

            if (SelectedCamera == null)
            {
                LogService.Instance.Error("未选择相机", LogSource);
                return false;
            }

            if (!SelectedCamera.IsConnected)
            {
                LogService.Instance.Error("相机未连接", LogSource);
                return false;
            }

            return true;
        }

        /// <summary>
        /// 验证 Die 的模板是否已创建
        /// </summary>
        private bool ValidateDieTemplates(DieCrackData dieCrackData, int dieIndex)
        {
            var leftTopModel = dieCrackData.CrackMark?
                .FirstOrDefault(s => s.ModelName == SelectDieCorner.LeftTop.ToString());

            if (leftTopModel == null)
            {
                LogService.Instance.Error($"Die{dieIndex + 1} 左上角没有制作模板", LogSource);
                return false;
            }

            var rightDownModel = dieCrackData.CrackMark?
                .FirstOrDefault(s => s.ModelName == SelectDieCorner.RightDown.ToString());

            if (rightDownModel == null)
            {
                LogService.Instance.Error($"Die{dieIndex + 1} 右下角没有制作模板", LogSource);
                return false;
            }

            return true;
        }

        /// <summary>
        /// 判断使用哪种拼接方式
        /// </summary>
        private void DetermineStitchMethod(int rowNum, int colNum)
        {
            // 小Die（只需1张图）使用硬拼接
            if (colNum == 1 && rowNum == 1)
            {
                useAlgStitch = false;
            }
            else
            {
                // 大Die根据选择的拼接类型决定
                if (SelectedStitchType == StitchSiteType.CognexDirectStitch)
                {
                    useAlgStitch = false;
                }
                else
                {
                    useAlgStitch = true;
                }
            }

            LogService.Instance.Info($"拼接方式: {(useAlgStitch ? "算法拼接" : "硬拼接")}", LogSource);
        }

        /// <summary>
        /// 状态变换  显示或隐藏 Site 和 Mark 区域  
        /// </summary>
        /// <returns></returns>
        public bool DrawAllRegions()
        {
            try
            {
                HObject regions = new HObject();
                if (ShowSiteRegion)
                {
                    foreach (var siteMap in CurrentDieSites)
                    {
                        HOperatorSet.ConcatObj(regions, siteMap.RegionFOV, out regions);
                    }

                    ImageDisplayService.AddContour(regions, "yellow", 1, "Crack");
                }
                else
                {
                    ImageDisplayService.ClearContours("Crack");
                }



                if (ShowMarkRegion)
                {
                    foreach (var mark in DieMarkList)
                    {
                        if (mark.MarkRegionInFov == null) continue;
                        ImageDisplayService.AttachROI(mark.MarkRegionInFov);
                    }
                }
                else
                {
                    foreach (var mark in DieMarkList)
                    {
                        if (mark.MarkRegionInFov == null) continue;
                        ImageDisplayService.DetachROI(mark.MarkRegionInFov);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"绘制Site区域异常: {ex.Message}", LogSource);
                return false;
            }
        }


        /// <summary>
        /// 生成二值掩膜图像
        /// </summary>
        /// <param name="width">图像宽度</param>
        /// <param name="height">图像高度</param>
        /// <param name="regions">已有的Region列表</param>
        /// <returns>二值掩膜图像（黑底白色区域）</returns>
        public HImage UpdateBinaryImgHalcon(HTuple width, HTuple height, List<HObject> regions)
        {
            if (width <= 0 || height <= 0)
            {
                return null;
            }

            HImage maskImage = null;
            HRegion allRegions = null;


            try
            {
                // 1. 创建全黑的空白图像
                maskImage = new HImage();
                maskImage.GenImageConst("byte", width, height);

                if (regions == null || regions.Count == 0)
                {
                    return maskImage;
                }

                // 2. 创建空区域
                allRegions = new HRegion();
                allRegions.GenEmptyRegion();

                // 3. 合并所有 Region
                foreach (var region in regions)
                {
                    if (region == null || !region.IsInitialized())
                    {
                        continue;
                    }

                    // HObject 转 HRegion 进行合并
                    HRegion tempRegion = new HRegion(region);
                    HRegion unionRegion = allRegions.Union2(tempRegion);

                    allRegions.Dispose();
                    allRegions = unionRegion;
                    tempRegion.Dispose();
                }

                // 4. 将区域绘制到图像上（白色=255）
                HImage resultImage = allRegions.PaintRegion(maskImage, 255.0, "fill");
                maskImage.Dispose();

                return resultImage;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"UpdateBinaryImgHalcon错误: {ex.Message}");
                maskImage?.Dispose();
                return null;
            }
            finally
            {
                allRegions?.Dispose();
            }
        }
        #endregion
    }
}
