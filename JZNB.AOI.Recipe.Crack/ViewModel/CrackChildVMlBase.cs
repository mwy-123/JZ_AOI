using HalconDotNet;
using JZNB.AOI.Algo;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.RecipeModel.Crack;
using JZNB.AOI.Model.RecipeModel.Crack.VMConfig;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.Recipe.Crack.Interface;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.Crack.ViewModel
{
    public abstract class CrackChildVMlBase : ViewModelBase
    {
        public  ICrackContext Context { get; set; }

        protected CrackChildVMlBase(ICrackContext context)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #region 便捷属性访问
        public IMotionService MotionService => Context.MotionService;
        public ICameraService CameraService => Context.CameraService;

        public IImageDisplayInterface ImageDisplayService => Context.ImageDisplayService;

        public ICamera SelectedCamera => Context.SelectedCamera;

        public LensConfig SelectLens => Context.SelectLens;

        public MeasureRecipe CurrentRecipe => Context.CurrentRecipe;

        public CrackInfo CrackInfo
        {
            get { return Context.CrackInfo; }
            set { Context.CrackInfo = value;  OnPropertyChanged(); }
        }


        public FrameData CurrentFrameData
        {
            get { return Context.CurrentFrameData; }
            set { Context.CurrentFrameData = value;  OnPropertyChanged(); }
        }



        public SelectCreateGoldenDieConfig SelectCreateGoldenDieConfig
        {
            get { return CrackInfo.SelectCreateGoldenDieConfig; }
            set { CrackInfo.SelectCreateGoldenDieConfig = value;  OnPropertyChanged(); }
        }


        public CrackCreateGoldenConfig CrackCreateGoldenConfig
        {
            get { return CrackInfo.CrackCreateGoldenConfig; }
            set { CrackInfo.CrackCreateGoldenConfig = value; OnPropertyChanged(); }
        }

        public TrainGoldenConfig TrainGoldenConfig
        {
            get { return CrackInfo.TrainGoldenConfig; }
            set { CrackInfo.TrainGoldenConfig = value; OnPropertyChanged(); }
        }

        public SetRegionInterestConfig SetRegionInterestConfig
        {
            get { return CrackInfo.SetRegionInterestConfig; }
            set { CrackInfo.SetRegionInterestConfig = value; OnPropertyChanged(); }
        }
        #endregion


        #region 强制子VM 实现属性 与 方法
        public abstract string LogSource { get; }

        public abstract void Save();

        public abstract void Load();
        #endregion

        #region 通用方法
        /// <summary>
        /// 获取当前Die的CrackData
        /// 包含制作的模板
        /// </summary>
        public DieCrackData GetCurrentDieCrackData(int dieIndex)
        {
            if (SelectCreateGoldenDieConfig.DieInfoList != null && dieIndex >= 0 && dieIndex < SelectCreateGoldenDieConfig.DieInfoList.Count)
            {
                return SelectCreateGoldenDieConfig.DieInfoList[dieIndex].CrackSelectDieData;
            }
            return null;
        }


        /// <summary>
        /// 获取当前Die的CrackData
        /// </summary>
        public DieCrackData GetCurrentDieCrackData(DieInfo die)
        {
            int dieIndex = CrackInfo.SelectUnit.DieInfos.IndexOf(die);
            return SelectCreateGoldenDieConfig.DieInfoList[dieIndex].CrackSelectDieData;
        }



        /// <summary>
        /// 验证 Die 的模板是否已创建
        /// </summary>
        public bool ValidateDieTemplates(DieCrackData dieCrackData, int dieIndex)
        {

            var leftTopModel = dieCrackData.CrackMark?.Where(s => s.ModelName == SelectDieCorner.LeftTop.ToString()).FirstOrDefault();

            if (leftTopModel == null)
            {
                LogService.Instance.Error($"Die{dieIndex + 1} 左上角没有制作模板");
                return false;
            }

            var rightDownModel = dieCrackData.CrackMark?.Where(s => s.ModelName == SelectDieCorner.RightDown.ToString()).FirstOrDefault();

            if (rightDownModel == null)
            {
                LogService.Instance.Error($"Die{dieIndex + 1} 右下角没有制作模板");
                return false;
            }

            return true;
        }


        /// <summary>
        /// 获取Die角点的实际坐标
        /// </summary>
        /// <param name="dieCrackData"></param>
        /// <param name="corner"></param>
        /// <param name="widthOffset"></param>
        /// <param name="heightOffset"></param>
        /// <returns></returns>
        public Position2D? GetDieCornerPos(DieCrackData dieCrackData, Position2D stagePos, SelectDieCorner corner, RectSize dieSize, ICamera selectedCamera, LensConfig selectLens)
        {
            // 1. 移动到理论位置
            MoveToTheoreticalCorner(stagePos, dieCrackData.DieRelativeUnitPos, corner, dieSize);

            // 2. 获取模板参数
            var findModelParam = GetFindModelParam(dieCrackData, corner);
            if (findModelParam == null) return null;

            // 3. 执行模板匹配并获取实际坐标
            return MatchTemplateAndGetPosition(findModelParam, selectedCamera, selectLens);
        }

        /// <summary>
        /// 移动到Die角点的理论位置
        /// </summary>
        public void MoveToTheoreticalCorner(Position2D unitStagePos,
            Position2D dieRelativeUnitPos,
            SelectDieCorner selectDieCorner,
            RectSize dieSize)
        {
            switch (selectDieCorner)
            {
                case SelectDieCorner.LeftTop:
                    MotionService.AxesAbsMove2D(new Position2D(
                        x: unitStagePos.X + dieRelativeUnitPos.X - dieSize.Width / 2,
                        y: unitStagePos.Y + dieRelativeUnitPos.Y + dieSize.Height / 2));
                    break;
                case SelectDieCorner.RightDown:
                    MotionService.AxesAbsMove2D(new Position2D(
                        x: unitStagePos.X + dieRelativeUnitPos.X + dieSize.Width / 2,
                        y: unitStagePos.Y + dieRelativeUnitPos.Y - dieSize.Height / 2));
                    break;
            }

        }

        /// <summary>
        /// 获取模板参数
        /// </summary>
        public FindModelParam GetFindModelParam(DieCrackData dieCrackData, SelectDieCorner corner)
        {
            var modelParam = dieCrackData.CrackMark.FirstOrDefault(s => s.ModelName == corner.ToString());

            if (modelParam == null)
            {
                LogService.Instance.Error($"{corner}没有制作模板，无法获取模板数据，请先制作模板");
            }

            return modelParam;
        }


        /// <summary>
        /// 执行模板匹配并转换为机械坐标
        /// </summary>
        public Position2D? MatchTemplateAndGetPosition(FindModelParam findModelParam, ICamera selectedCamera, LensConfig selectLens)
        {
            if (selectedCamera == null || selectLens == null) return null;

            // 抓取图像
            FrameData frameData = SelectedCamera.GrabOne();

            // 执行模板匹配
            if (!HalconService.FindShapeModel(
                frameData.ToHObject(),
                findModelParam,
                out ShapeMatchResult matchResult))
            {
                LogService.Instance.Error("模板匹配失败");
                return null;
            }

            // 转换像素坐标到机械坐标
            Position2D currentStagePos = MotionService.GetXYStagePos();

            return HalconService.GetPixePosToStagePos(
                new Position2D(x: matchResult.Column, y: matchResult.Row),
                findModelParam.ModelCenter,
                currentStagePos,
                selectLens.PixelSizeCaliResult.Mat2D);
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
        public void CalculateSiteGridParameters(double phyDieWidth, double phyDieHeight, double cameraWidth, double cameraHeight, double pixelSizeX, double pixelSizeY, out int colNum, out int rowNum, out double stepCol, out double stepRow, out int pxUseImgWidth, out int pxUseImgHeight,
            out int stitchImgWidth, out int stitchImgHeight)
        {
            //单张Site图像的物理尺寸
            double phySiteWidth, phySiteHeight;

            // 最小列数和行数
            int minColNum, minRowNum;

            // ========== 计算列方向（水平方向）==========
            // 单张图像去掉两侧外边重叠后的有效宽度
            double effectiveWidthSingle = (cameraWidth - CrackCreateGoldenConfig.RowOutsideOverlapPix * 2) * pixelSizeX;

            if (phyDieWidth <= effectiveWidthSingle)
            {
                // 一张图就够了
                phySiteWidth = effectiveWidthSingle;
                minColNum = 1;
            }
            else
            {
                // 需要多张图拼接，考虑内侧重叠
                phySiteWidth = (cameraWidth - CrackCreateGoldenConfig.RowInsideOverlapPix - CrackCreateGoldenConfig.RowOutsideOverlapPix) * pixelSizeX;
                minColNum = 2;
            }

            // ========== 计算行方向（垂直方向）==========
            double effectiveHeightSingle = (cameraHeight - CrackCreateGoldenConfig.ColOutsideOverlapPix * 2) * pixelSizeY;

            if (phyDieHeight <= effectiveHeightSingle)
            {
                phySiteHeight = effectiveHeightSingle;
                minRowNum = 1;
            }
            else
            {
                phySiteHeight = (cameraHeight - CrackCreateGoldenConfig.ColInsideOverlapPix - CrackCreateGoldenConfig.ColOutsideOverlapPix) * pixelSizeY;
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
                pxUseImgWidth = (int)Math.Ceiling(stepCol / pixelSizeX) + CrackCreateGoldenConfig.RowOutsideOverlapPix * 2;
            }
            else
            {
                pxUseImgWidth = (int)Math.Ceiling(stepCol / pixelSizeX) + CrackCreateGoldenConfig.RowInsideOverlapPix + CrackCreateGoldenConfig.RowOutsideOverlapPix;
            }

            if (rowNum == 1)
            {
                pxUseImgHeight = (int)Math.Ceiling(stepRow / pixelSizeY) + CrackCreateGoldenConfig.ColOutsideOverlapPix * 2;
            }
            else
            {
                pxUseImgHeight = (int)Math.Ceiling(stepRow / pixelSizeY) + CrackCreateGoldenConfig.ColInsideOverlapPix + CrackCreateGoldenConfig.ColOutsideOverlapPix;
            }

            // ========== 计算拼接后的整体图像大小 ==========
            stitchImgWidth = (int)Math.Ceiling(phyDieWidth / pixelSizeX) + CrackCreateGoldenConfig.RowOutsideOverlapPix * 2;

            // 四字节对齐
            if (stitchImgWidth % 4 != 0)
            {
                stitchImgWidth = (stitchImgWidth / 4 + 1) * 4;
            }

            stitchImgHeight = (int)Math.Ceiling(phyDieHeight / pixelSizeY) + CrackCreateGoldenConfig.ColOutsideOverlapPix * 2;
        }


        /// <summary>
        /// 计算 Site 在拼接图上的位置
        /// </summary>
        public void CalculateStitchPosition(
            SiteMap site, int row, int col,
            int rowNum, int colNum,
            double stepRow, double stepCol,
            double pixelSizeX, double pixelSizeY)
        {
            // X 方向（列方向）位置计算
            if (colNum == 1)
            {
                // 只有一列，居中放置
                site.StitchImgX = CrackCreateGoldenConfig.RowOutsideOverlapPix;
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
                site.StitchImgY = CrackCreateGoldenConfig.ColOutsideOverlapPix;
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
        public void CreateSiteRegionFOV(SiteMap site, int pxUseImgWidth, int pxUseImgHeight)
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
                LogService.Instance.Error($"创建Site FOV区域失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 执行扫描拍照和图像拼接
        /// </summary>
        /// <param name="dieIndex">第几个Die</param>
        /// <param name="dieLeftTop">左上角机械坐标</param>
        /// <param name="rowNum">Site行数</param>
        /// <param name="colNum">Site列数</param>
        /// <param name="stepRow">Site行步距</param>
        /// <param name="stepCol">Site列步距</param>
        /// <param name="pixelSizeX">像素当量X</param>
        /// <param name="pixelSizeY">像素当量Y</param>
        /// <param name="pxUseImgWidth">单张Site图像宽</param>
        /// <param name="pxUseImgHeight">单张Site图像高</param>
        /// <param name="stitchImgWidth">整个Die拼接图宽</param>
        /// <param name="stitchImgHeight">整个Die拼接图高</param>
        /// <param name="cameraWidth">使用相机的宽</param>
        /// <param name="cameraHeight">使用相机的高</param>
        /// <returns></returns>
        public async Task<ObservableCollection<SiteMap>> RunStitchWithOverlap(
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
                double outsidePhysicsOffsetX = CrackCreateGoldenConfig.RowOutsideOverlapPix * pixelSizeX;
                double outsidePhysicsOffsetY = CrackCreateGoldenConfig.ColOutsideOverlapPix * pixelSizeY;

                // ========== 2. 算法拼接需要检查内侧重叠像素 ==========
                if (CrackInfo.useAlgStitch)
                {
                    if (CrackCreateGoldenConfig.RowInsideOverlapPix < 100 || CrackCreateGoldenConfig.ColInsideOverlapPix < 100)
                    {
                        LogService.Instance.Error("算法拼接需要内侧重叠像素至少100");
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
                bool isSnakePattern = (CrackCreateGoldenConfig.SelectedScanPattern == ScanPatternType.Snake);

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
                        HImage capturedImage = await MoveAndCapture(stagePosX, stagePosY,dieIndex, rowNum,colNum);
                        if (capturedImage == null)
                        {
                            LogService.Instance.Error(
                                $"Die{dieIndex + 1} Row{rowIndex} Col{colIndex} 拍照失败");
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
                            $"Die{dieIndex + 1} [{rowIndex},{colIndex}] 拍照完成");
                    }
                }

                // ========== 6. 执行图像拼接 ==========
                HImage stitchedImage = await StitchImages(
                    siteList, stitchImgWidth, stitchImgHeight);

                if (stitchedImage != null)
                {
                    CrackCreateGoldenConfig.DieStitchImageList.Add(stitchedImage);
                    LogService.Instance.Info($"Die{dieIndex + 1} 拼接完成");
                }
                else
                {
                    LogService.Instance.Error($"Die{dieIndex + 1} 拼接失败");
                }

                return siteList;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"扫描拼接异常: {ex.Message}\n{ex.StackTrace}");
                return null;
            }
        }


        /// <summary>
        /// 计算X方向（水平）的Stage位置
        /// </summary>
        public double CalculateStagePosX(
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
        public double CalculateStagePosY(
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
        /// <param name="x">机械位置X</param>
        /// <param name="y">机械位置Y</param>
        /// <param name="dieIndex">当前那个Die</param>
        /// <param name="row">当前哪一行</param>
        /// <param name="col">当前哪一列</param>
        /// <returns></returns>
        public async Task<HImage> MoveAndCapture(double x, double y,int dieIndex,int row,int col)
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
                    LogService.Instance.Error($"移动到位置 ({x:F4}, {y:F4}) 失败");
                    return null;
                }

                // 等待稳定（可根据实际情况调整）
                await Task.Delay(50);

                // 获取对应的相机  并拍照
                ICamera camera = CameraService.GetCamera(CrackInfo.SelectedCameraType);
                FrameData frameData = camera.GrabOne();
                if (frameData == null)
                {
                    LogService.Instance.Error("拍照失败，未获取到图像");
                    return null;
                }

                string imgName = $"Die{dieIndex}_Row{row}_Col{col}.jpg";
                string fullPath = Path.Combine(CrackCreateGoldenConfig.SiteImagePath, imgName);

                // 确保目录存在
                if (!Directory.Exists(CrackCreateGoldenConfig.SiteImagePath))
                {
                    Directory.CreateDirectory(CrackCreateGoldenConfig.SiteImagePath);
                }

                // 保存图片（自动释放Bitmap）
                using (var bmp = frameData.ToBitmap())
                {
                    bmp.Save(fullPath, ImageFormat.Jpeg);
                }

                // 转换为HImage
                HImage image = frameData.ToHImage();

                return image;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"移动拍照异常: {ex.Message}");
                return null;
            }
        }


        public HImage MoveAndCapture(Position2D stagePos)
        {
            try
            {
                MotionService.AxesAbsMove2D(stagePos);

                Thread.Sleep(20);
                // 获取对应的相机  并拍照
                ICamera camera = CameraService.GetCamera(CrackInfo.SelectedCameraType);
                FrameData frameData = camera.GrabOne();
                if (frameData == null)
                {
                    LogService.Instance.Error("拍照失败，未获取到图像");
                    return null;
                }

                // 转换为HImage
                HImage image = frameData.ToHImage();
                return image;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"移动拍照异常: {ex.Message}");
                return null;
            }
        }


        /// <summary>
        /// 处理拍摄的图像（裁剪）
        /// </summary>
        public HImage ProcessCapturedImage(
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
                LogService.Instance.Error($"图像裁剪异常: {ex.Message}");
                return capturedImage;
            }
        }


        /// <summary>
        /// 创建带图像的 SiteMap
        /// </summary>
        public SiteMap CreateSiteMapWithImage(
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
                    + CrackCreateGoldenConfig.RowOutsideOverlapPix - CrackCreateGoldenConfig.RowInsideOverlapPix;
            }

            if (rowIndex == 0)
            {
                scanSiteY = 0;
            }
            else
            {
                // scanSiteY = 行数 × 步距像素 + 外侧重叠 - 内侧重叠
                scanSiteY = rowIndex * (int)Math.Ceiling(stepRow / pixelSizeY)
                    + CrackCreateGoldenConfig.ColOutsideOverlapPix - CrackCreateGoldenConfig.ColInsideOverlapPix;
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
                stitchImgX = CrackCreateGoldenConfig.RowOutsideOverlapPix + colIndex * (int)Math.Ceiling(stepCol / pixelSizeX);
            }

            if (rowIndex == 0)
            {
                stitchImgY = 0;
            }
            else
            {
                // 外侧重叠 + 行数 × 步距像素
                stitchImgY = CrackCreateGoldenConfig.ColOutsideOverlapPix + rowIndex * (int)Math.Ceiling(stepRow / pixelSizeY);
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
        public async Task<HImage> StitchImages(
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
                if (CrackInfo.useAlgStitch)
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
                LogService.Instance.Error($"图像拼接异常: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 使用算法库进行拼接
        /// </summary>
        public async Task<HImage> StitchWithAlgorithm(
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
                            (int)CrackCreateGoldenConfig.SelectedStitchType);

                        if (algRtn != 0)
                        {
                            LogService.Instance.Error($"算法拼接推送图像失败，位置:[{site.Row},{site.Col}]");
                            return null;
                        }
                    }

                    // 生成拼接结果
                    int result = GoldenTemplate.GoldenTemplate_GenerateRoughDie(
                        gt, stitchImgWidth, stitchImgHeight, out JZMat roughDie);

                    if (result != 0)
                    {
                        LogService.Instance.Error("算法生成拼接图失败");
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
        public HImage StitchWithHalcon(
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
                        LogService.Instance.Warn($"Site [{site.Row},{site.Col}] 图像为空，跳过");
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
                    LogService.Instance.Error("没有有效的图像用于拼接");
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
                    $"拼接完成：{validCount}张图 → {stitchImgWidth}x{stitchImgHeight}");

                return new HImage(ho_StitchedImage);
            }
            catch (HalconException hex)
            {
                LogService.Instance.Error($"Halcon拼接异常: {hex.GetErrorCode()} - {hex.GetErrorMessage()}");
                return null;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"拼接异常: {ex.Message}");
                return null;
            }
            finally
            {
                ho_TempImages?.Dispose();
                // 注意：ho_StitchedImage 不释放，已经被 HImage 引用
            }
        }

        /// <summary>
        /// 生成二值掩膜图像
        /// </summary>
        /// <param name="width">图像宽度</param>s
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
