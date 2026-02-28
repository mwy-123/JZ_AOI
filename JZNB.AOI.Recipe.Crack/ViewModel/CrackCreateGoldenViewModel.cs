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
using JZNB.AOI.Recipe.Crack.Interface;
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
    public partial class CrackCreateGoldenViewModel : CrackChildVMlBase
    {

        [ObservableProperty]
        private ICrackContext crackBaseData;



        public override string LogSource => "CrackCreateGoldenVM";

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
        /// 当前选中的Die索引
        /// </summary>
        [ObservableProperty]
        private int selectedDieIndex = 0;

        /// <summary>
        /// 用于UI Grid显示的扁平化Site列表（当前Die的所有Site）
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<SiteMap> currentDieSites = new();

        /// <summary>
        /// 当前对位区域标记选择的项
        /// </summary>
        [ObservableProperty]
        private CrackPosMark currentSelectDieMark = new();


        /// <summary>
        /// 是否启用模板训练优化
        /// </summary>
        [ObservableProperty]
        private bool optimizeGddTrain;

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

        #region 构造函数
        public CrackCreateGoldenViewModel(ICrackContext crackBaseData) : base(crackBaseData)
        {
            CrackBaseData = crackBaseData;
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
                CrackCreateGoldenConfig.SiteMapList.Clear();
                CurrentDieSites.Clear();
                CrackCreateGoldenConfig.DieStitchImageList.Clear();

                CrackCreateGoldenConfig.ColNums.Clear();
                CrackCreateGoldenConfig.RowNums.Clear();
                CrackCreateGoldenConfig.StepCols.Clear();
                CrackCreateGoldenConfig.StepRows.Clear();

                // ==================== 3. 获取基础参数 ====================
                double pixelSizeX = SelectLens.PixelSizeCaliResult.PixelSizeX;
                double pixelSizeY = SelectLens.PixelSizeCaliResult.PixelSizeY;
                double cameraWidth = SelectedCamera.Config.Width;
                double cameraHeight = SelectedCamera.Config.Height;

                int dieIndex = 0;

                // ==================== 4. 遍历每个 Die ====================
                foreach (var die in CrackInfo.SelectUnit.DieInfos)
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
                    var actualLeftTop = GetDieCornerPos(
                        currentDieCrackData,
                        currentDieCrackData.LeftTopMarkPos,
                        SelectDieCorner.LeftTop,
                        currentDieCrackData.DieSize,SelectedCamera,SelectLens);

                    if (actualLeftTop == null)
                    {
                        LogService.Instance.Error($"Die{dieIndex + 1} 获取左上角位置失败", LogSource);
                        dieIndex++;
                        continue;
                    }

                    var actualRightDown = GetDieCornerPos(
                        currentDieCrackData,
                        currentDieCrackData.RightDownMarkPos,
                        SelectDieCorner.RightDown,
                        currentDieCrackData.DieSize, SelectedCamera, SelectLens);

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

                    ///========== 4.3 计算 Site 网格参数 ==========
                    CalculateSiteGridParameters(
                        phyDieWidth, phyDieHeight,
                        cameraWidth, cameraHeight,
                        pixelSizeX, pixelSizeY,
                        out int calcColNum, out int calcRowNum,
                        out double calcStepCol, out double calcStepRow,
                        out int pxUseImgWidth, out int pxUseImgHeight,
                        out int stitchImgWidth, out int stitchImgHeight);

                    // 更新属性
                    CrackCreateGoldenConfig.ColNums.Add(calcColNum);
                    CrackCreateGoldenConfig.RowNums.Add(calcRowNum);
                    CrackCreateGoldenConfig.StepCols.Add(calcStepCol);
                    CrackCreateGoldenConfig.StepRows.Add(calcStepRow);

                    // ========== 4.4 判断拼接方式 ==========
                    DetermineStitchMethod(calcRowNum, calcColNum);

                    // ========== 4.5 执行扫描拍照和拼接 ==========
                    var dieSiteList = await RunStitchWithOverlap(
                        dieIndex,                   //第几个Die
                        actualLeftTop,          // 左上角机械坐标
                        calcRowNum, calcColNum,   //Site行列数
                        calcStepRow, calcStepCol,    //Site步距（mm）
                        pixelSizeX, pixelSizeY,           //像素当量
                        pxUseImgWidth, pxUseImgHeight,  //单张Site图像宽高
                        stitchImgWidth, stitchImgHeight,    //整个Die拼接图宽高
                        cameraWidth, cameraHeight);         //使用相机的宽高

                    if (dieSiteList != null && dieSiteList.Count > 0)
                    {
                        CrackCreateGoldenConfig.SiteMapList.Add(dieSiteList);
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
                if (CrackCreateGoldenConfig.SiteMapList.Count > 0)
                {
                    UpdateDisplaySiteList(0);

                    // 显示第一个Die的拼接图
                    if (CrackCreateGoldenConfig.DieStitchImageList.Count > 0)
                    {
                        CrackCreateGoldenConfig.CurrentDieStitchImage = CrackCreateGoldenConfig.DieStitchImageList[0];
                    }
                }

                LogService.Instance.Info(
                    $"检测区域初始化完成，共 {CrackCreateGoldenConfig.SiteMapList.Count} 个 Die，" +
                    $"每个 Die 包含 {CrackCreateGoldenConfig.RowNums[dieIndex]}x{CrackCreateGoldenConfig.ColNums[dieIndex]} = {CrackCreateGoldenConfig.RowNums[dieIndex] * CrackCreateGoldenConfig.ColNums[dieIndex]} 个 Site", LogSource);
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
            if (CrackCreateGoldenConfig.DieStitchImageList.Count <= 0 || CrackCreateGoldenConfig.DieStitchImageList[SelectedDieIndex] == null)
            {
                LogService.Instance.Error($"没有生成对应的DieMap图", LogSource);
                return;
            }


            CrackCreateGoldenConfig.CurrentDieStitchImage = CrackCreateGoldenConfig.DieStitchImageList[SelectedDieIndex];
            CurrentFrameData = FrameData.FromHObject(CrackCreateGoldenConfig.CurrentDieStitchImage);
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
            if (CrackBaseData.CurrentRecipe == null || this.CrackCreateGoldenConfig.CurrentDieStitchImage == null)
            {
                LogService.Instance.Error($"请先初始化检测区域！", LogSource);
                return;
            }

            ShowMarkRegion = true;

            CrackPosMark newMark = new();
            string markName = $"{newMark.CrackPosMarkType.ToString()}{CrackCreateGoldenConfig.DieMarkList.Count}";
            newMark.MarkRegionInFov = ImageDisplayService.DrawRectangle(markName);
            CrackCreateGoldenConfig.DieMarkList.Add(newMark);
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
            CrackCreateGoldenConfig.DieMarkList.Remove(CurrentSelectDieMark);
        }

        [RelayCommand]
        public void CreateThreshold()
        {
            if (CrackCreateGoldenConfig.DieMarkList == null || CrackCreateGoldenConfig.DieMarkList.Count == 0)
            {
                LogService.Instance.Error("请先进行标记！");
                return;
            }

            HTuple width = new HTuple(), height = new HTuple();

            try
            {
                List<HObject> validRegions = new List<HObject>();

                foreach (var mark in CrackCreateGoldenConfig.DieMarkList)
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

                CrackCreateGoldenConfig.CurrentDieStitchImage.GetImageSize(out width, out height);

                using (HImage maskImage = UpdateBinaryImgHalcon(width, height, validRegions))
                {

                    if (maskImage == null)
                    {
                        LogService.Instance.Error("生成掩膜图像失败！");
                        return;
                    }

                    // 5. 保存图像
                    // 获取索引，如果不存在返回 -1
                    int imageindex = CrackCreateGoldenConfig.DieStitchImageList.IndexOf(CrackCreateGoldenConfig.CurrentDieStitchImage);

                    if (imageindex < 0)
                    {
                        LogService.Instance.Error("未找到当前Die大图在列表中的索引，保存失败！");
                        return;
                    }

                    CrackCreateGoldenConfig.DieMarkPosImagePath = Path.Combine(CrackBaseData.CurrentRecipe.RecipeFullPath, CrackBaseData.CrackInfo.Name, $"DieMarkPosImage{imageindex}.bmp");

                    string directory = Path.GetDirectoryName(CrackCreateGoldenConfig.DieMarkPosImagePath);
                    if (!Directory.Exists(directory))
                    {
                        Directory.CreateDirectory(directory);
                    }

                    HOperatorSet.WriteImage(maskImage, "bmp", 0, CrackCreateGoldenConfig.DieMarkPosImagePath);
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
            if (CrackCreateGoldenConfig.DieMarkPosImagePath == "" || !File.Exists(CrackCreateGoldenConfig.DieMarkPosImagePath))
            {
                LogService.Instance.Error($"未找到已经保存的标记区域，无法查看！", LogSource);
                return;
            }

            HObject hImage = new HObject();
            HOperatorSet.ReadImage(out hImage, CrackCreateGoldenConfig.DieMarkPosImagePath);

            CrackBaseData.CurrentFrameData = FrameData.FromHObject(hImage);
            ShowMarkRegion = false;
            ShowSiteRegion = false;
        }
        #endregion


        #region 方法
        /// <summary>
        /// 更新显示的 Site 列表（用于UI绑定）
        /// </summary>
        private void UpdateDisplaySiteList(int dieIndex)
        {
            CurrentDieSites.Clear();

            if (dieIndex >= 0 && dieIndex < CrackCreateGoldenConfig.SiteMapList.Count)
            {
                SelectedDieIndex = dieIndex;

                foreach (var site in CrackCreateGoldenConfig.SiteMapList[dieIndex])
                {
                    CurrentDieSites.Add(site);
                }

                // 更新 Grid 尺寸
                if (CrackCreateGoldenConfig.SiteMapList[dieIndex].Count > 0)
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
            if (dieIndex >= 0 && dieIndex < CrackCreateGoldenConfig.SiteMapList.Count)
            {
                UpdateDisplaySiteList(dieIndex);
            }
        }

        /// <summary>
        /// 验证初始化参数
        /// </summary>
        private bool ValidateInitParameters()
        {
            if (CrackInfo.SelectUnit == null)
            {
                LogService.Instance.Error("未选择检测的Unit", LogSource);
                return false;
            }

            if (CrackInfo.SelectUnit.DieInfos == null || CrackInfo.SelectUnit.DieInfos.Count == 0)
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

            if (!CrackBaseData.SelectedCamera.IsConnected)
            {
                LogService.Instance.Error("相机未连接", LogSource);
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
                CrackInfo.useAlgStitch = false;
            }
            else
            {
                // 大Die根据选择的拼接类型决定
                if (CrackCreateGoldenConfig.SelectedStitchType == StitchSiteType.CognexDirectStitch)
                {
                    CrackInfo.useAlgStitch = false;
                }
                else
                {
                    CrackInfo.useAlgStitch = true;
                }
            }

            LogService.Instance.Info($"拼接方式: {(CrackInfo.useAlgStitch ? "算法拼接" : "硬拼接")}", LogSource);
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

                    CrackBaseData.ImageDisplayService.AddContour(regions, "yellow", 1, "Crack");
                }
                else
                {
                    CrackBaseData.ImageDisplayService.ClearContours("Crack");
                }



                if (ShowMarkRegion)
                {
                    foreach (var mark in CrackCreateGoldenConfig.DieMarkList)
                    {
                        if (mark.MarkRegionInFov == null) continue;
                        CrackBaseData.ImageDisplayService.AttachROI(mark.MarkRegionInFov);
                    }
                }
                else
                {
                    foreach (var mark in CrackCreateGoldenConfig.DieMarkList)
                    {
                        if (mark.MarkRegionInFov == null) continue;
                        CrackBaseData.ImageDisplayService.DetachROI(mark.MarkRegionInFov);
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





        #endregion

        public override void Save()
        {
        }

        public override void Load()
        {
        }
    }
}
