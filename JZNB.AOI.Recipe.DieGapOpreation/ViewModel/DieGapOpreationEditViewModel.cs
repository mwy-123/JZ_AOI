using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Camera;
using JZNB.AOI.Controls.ViewModels.CameraDebugCali;
using JZNB.AOI.Controls.Views.Camera;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Model.UIInteraction;
using JZNB.AOI.Model.VisionCalculate.CaliperInfo;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using ScottPlot;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Path = System.IO.Path;
using System.Drawing;
using JZNB.AOI.Model.Recipe;

namespace JZNB.AOI.Recipe.DieGapOpreation.ViewModel
{
    public partial class DieGapOpreationEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        private JZNB.AOI.Model.RecipeModel.DieGapOpreation _dieGapOpreation;
        // 测高点(Height)+拍照点(Capture)为一组，最多6组
        private const int MaxPairs = 6;
        private readonly ICameraService _cameraService;
        private readonly IMotionService _motionService;
        private readonly IHeightMeasureSensorService? _heightMeasureSensorService;

        private MeasureRecipe? _currentRecipe;

        public event Action<MeasureRecipe>? SaveRecipeDataEvent;

        public DieGapOpreationEditViewModel()
        {
            _cameraService = NavContainer.NavService.Services?.GetRequiredService<ICameraService>();
            _motionService = NavContainer.NavService.Services?.GetRequiredService<IMotionService>();
            _heightMeasureSensorService = NavContainer.NavService.Services?.GetService<IHeightMeasureSensorService>();

            StatusText = "就绪";
            CurrentImageSourceHint = "当前图像：未选择";
            LastMeasureSummary = "ROI=0";
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _currentRecipe = recipe;
            _dieGapOpreation = recipeModule as Model.RecipeModel.DieGapOpreation;
            
        }

        public bool SaveRecipeData()
        {
            if (_currentRecipe == null) return false;
            SaveRecipeDataEvent?.Invoke(_currentRecipe);
            return true;
        }

        public bool RunTeach() => true;
        public bool CancelTeach() => true;

        public void UnLoadedView(object sender, System.Windows.RoutedEventArgs e) => SaveRecipeData();

        #region 点位组数限制（测高+拍照 为一组）

        private int GetPairCount()
        {
            // 组数定义：测高点与拍照点分别计数，组数 = max(HeightCount, CaptureCount)
            // 允许先加满6个测高点，再加满6个拍照点（或反过来）。
            int h = Sites.Count(s => s.SiteType == DieGapSiteType.Height);
            int c = Sites.Count(s => s.SiteType == DieGapSiteType.Capture);
            return Math.Max(h, c);
        }

        private bool CanAddManualPoint(DieGapSiteType type, out string reason)
        {
            reason = string.Empty;

            // 需求口径：限制的是“测高点+拍照点为一组”的组数。
            // 對於“手動添加”而言，允許先把6個測高點加滿，再補齊6個拍照點。
            // 因此這裡按 typePairCount = max(HeightCount, CaptureCount) 來限制即可。
            int h = Sites.Count(s => s.SiteType == DieGapSiteType.Height) + (type == DieGapSiteType.Height ? 1 : 0);
            int c = Sites.Count(s => s.SiteType == DieGapSiteType.Capture) + (type == DieGapSiteType.Capture ? 1 : 0);
            int predictedPairCount = Math.Max(h, c);

            if (predictedPairCount > MaxPairs)
            {
                reason = $"最多{MaxPairs}组点位（测高+拍照为一组）";
                return false;
            }

            return true;
        }

        // 保留兼容：旧调用点如果还在，转到新实现（可后续删除）
        private bool CanAddManualPoint(out string reason) => CanAddManualPoint(DieGapSiteType.Height, out reason);

        private bool CanAddUnitMapPoint(DieGapSiteType type, int unitRow, int unitCol, out string reason)
        {
            reason = string.Empty;

            // UnitMap 选点：不要求 Height 与 Capture 必须落在同一个 (unitRow, unitCol)
            // 仅限制“组数 = max(HeightCount, CaptureCount)”不超过 MaxPairs。
            int h = Sites.Count(s => s.SiteType == DieGapSiteType.Height) + (type == DieGapSiteType.Height ? 1 : 0);
            int c = Sites.Count(s => s.SiteType == DieGapSiteType.Capture) + (type == DieGapSiteType.Capture ? 1 : 0);
            int predictedPairCount = Math.Max(h, c);

            if (predictedPairCount > MaxPairs)
            {
                reason = $"最多{MaxPairs}组点位（测高+拍照为一组）";
                return false;
            }

            // 同一组内同类型最多一个（仍按 UnitRow/UnitCol 去重，防止用户重复点同一个位置）
            bool typeExists = Sites.Any(s => s.UnitRow == unitRow && s.UnitCol == unitCol && s.SiteType == type);
            if (typeExists)
            {
                reason = $"该位置(row={unitRow}, col={unitCol})已存在{type}点";
                return false;
            }

            return true;
        }

        #endregion

        #region UnitMap

        // UnitMap上当前用于“选点”的ROI（只保留一个）
        private RoiItem? _unitMapPickRoi;

        // 当前待确认的点位类型
        private DieGapSiteType? _pendingPickType;

        [ObservableProperty] private string unitMapLoadHint = string.Empty;
        [ObservableProperty] private FrameData? unitMapImageSource;
        [ObservableProperty]
        private IImageDisplayInterface? unitMapDisplayService;
        [RelayCommand]
        private void LoadUnitMapFromWaferInfo()
        {
            if (_currentRecipe?.WaferMapInfo == null)
            {
                UnitMapLoadHint = "WaferMapInfo为空";
                StatusText = "加载UnitMap失败";
                return;
            }
            var unitRW = _currentRecipe.WaferUnitInfo.TemplateUnitRowColumn;
            var unit = _currentRecipe.WaferMapInfo.GetUnitByRowCol(unitRW);
            var waferUnitInfo = _currentRecipe.WaferUnitInfo;
            string dir = Path.Combine(_currentRecipe.RecipeAttachmentPath, waferUnitInfo.Name);
            Directory.CreateDirectory(dir);

            string imagePath = Path.Combine(dir, waferUnitInfo.UnitImageSaveName);
            if (!File.Exists(imagePath))
            {
                UnitMapLoadHint = $"未找到：{waferUnitInfo.UnitImageSaveName}";
                StatusText = $"加载UnitMap失败：{imagePath}";
                return;
            }

            using (var bmp = new Bitmap(imagePath))
            {
                UnitMapImageSource = FrameData.FromBitmap((Bitmap)bmp.Clone());
            }

            waferUnitInfo.UnitImageFullPath = imagePath;

            UnitMapLoadHint = $"已加载：{waferUnitInfo.UnitImageFullPath}";
            StatusText = "UnitMap加载成功（请选点/添加点位）";
        }

        private bool EnsureUnitMapDisplayReady(string when)
        {
            if (UnitMapImageSource?.Data == null)
            {
                StatusText = $"[{when}] UnitMap未加载";
                return false;
            }

            if (UnitMapDisplayService == null)
            {
                StatusText = $"[{when}] UnitMap显示控件未就绪（UnitMapDisplayService为空）";
                return false;
            }

            return true;
        }

        private void AddSiteFromUnitMapRoiCenter(DieGapSiteType type, string roiName)
        {
            if (!EnsureUnitMapDisplayReady($"Pick{type}")) return;

            try
            {
                // 可选：每次选点前清一下旧ROI，避免越画越多
                UnitMapDisplayService!.ClearROIs();

                // 1) 画矩形ROI（用户拖拽完成后返回 RoiItem）
                var roi = UnitMapDisplayService.DrawRectangle(roiName);

                // 关键：把用户拖拽后的 drawing object 参数同步回 RoiItem 的 X/Y/Width/Height（或 Row/Col）
                roi.GenerateParameter(isGenRegion: false);

                int unitRow = (int)Math.Round(roi.CenterRow);
                int unitCol = (int)Math.Round(roi.CenterCol);
                if (!CanAddUnitMapPoint(type, unitRow, unitCol, out string reason))
                {
                    StatusText = reason;
                    return;
                }

                UnitMapDisplayService.AttachROI(roi);
                UnitMapDisplayService.SetCrosshair(true);
                UnitMapDisplayService.SetCrosshairCenter(roi.CenterRow, roi.CenterCol);

                // 3) 以ROI中心作为点位（第1步先把 row/col 写进表格）
                var site = DieGapSiteItem.FromStage(type, x: GetCurrentX(), y: GetCurrentY(), z: GetCurrentZ());
                site.UnitRow = unitRow;
                site.UnitCol = unitCol;
                site.Status = "Picked(UnitMap)";

                Sites.Add(site);
                SelectedSite = site;
                StatusText = $"已选点：{type} (row={site.UnitRow}, col={site.UnitCol})";
            }
            catch (Exception ex)
            {
                StatusText = $"UnitMap选点异常：{ex.Message}";
            }
        }

        [RelayCommand]  
        private void BeginPickHeightOnUnitMap()
        {
            BeginPickOnUnitMap(DieGapSiteType.Height, "PickHeight");
        }

        [RelayCommand]
        private void BeginPickCaptureOnUnitMap()
        {
            BeginPickOnUnitMap(DieGapSiteType.Capture, "PickCapture");
        }

        private void BeginPickOnUnitMap(DieGapSiteType type, string roiName)
        {
            if (!EnsureUnitMapDisplayReady($"BeginPick-{type}")) return;

            // 这里不要用GetPairCount卡死（因为可能是在补齐已有组的另一种类型）。
            // 是否超限在 ConfirmPickOnUnitMap 里按实际选中的 row/col 再判断。

            try
            {
                _pendingPickType = type;

                // 清掉旧ROI
                UnitMapDisplayService!.ClearROIs();

                // 创建一个默认矩形ROI（当前控件实现就是在图像中心生成）
                var roi = UnitMapDisplayService.DrawRectangle(roiName);
                if (roi == null)
                {
                    StatusText = $"BeginPick失败：DrawRectangle返回null";
                    return;  
                }

                // 生成drawing object参数（此时是默认位置）
                roi.GenerateParameter(isGenRegion: false);
                  
                // 记录为当前选点ROI
                _unitMapPickRoi = roi; 

                // 显示ROI与十字中心（初始在ROI中心）
                UnitMapDisplayService.AttachROI(roi);
                UnitMapDisplayService.SetCrosshair(true);
                UnitMapDisplayService.SetCrosshairCenter(roi.CenterRow, roi.CenterCol);

                StatusText = $"已进入{type}选点：请拖动/调整ROI到目标位置，然后点击【确认添加】";
            }
            catch (Exception ex)
            {
                StatusText = $"BeginPick异常：{ex.Message}";
            }
        }
        [RelayCommand]
        private void ConfirmPickOnUnitMap()
        {
            if (!EnsureUnitMapDisplayReady("ConfirmPick")) return;

            if (_pendingPickType == null)
            {
                StatusText = "请先点击【选测高点(画框)】或【选拍照点(画框)】";
                return;
            }

            if (_unitMapPickRoi == null)
            {
                StatusText = "当前没有选点ROI，请先点击【选点(画框)】";
                return;
            }

            try
            {
                // 关键：同步用户拖动后的ROI参数
                _unitMapPickRoi.GenerateParameter(isGenRegion: false);

                var row = _unitMapPickRoi.CenterRow;
                var col = _unitMapPickRoi.CenterCol;

                int unitRow = (int)Math.Round(row);
                int unitCol = (int)Math.Round(col);
                    
                if (!CanAddUnitMapPoint(_pendingPickType.Value, unitRow, unitCol, out string reason))
                {
                    StatusText = reason;
                    return;
                }

                // （不再做吸附/修正，Height/Capture可不同位置）
                 
                // 更新十字中心到最终位置 
                UnitMapDisplayService!.SetCrosshair(true);
                UnitMapDisplayService.SetCrosshairCenter(row, col);

                HTuple mat = new HTuple();
                //获取对应的机械坐标
                string matPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _currentRecipe.WaferUnitInfo.RecipeMoudelDirectory, _currentRecipe.WaferUnitInfo.UnitMatSaveName);
                if (!File.Exists(matPath))
                {
                    LogService.Error($"文件不存在: {matPath}", "DieGapEdit");
                }
                bool res = HalconService.ReadTupele(matPath, out mat);
                if (!res)
                {
                    LogService.Error($"Mat读取失败: {matPath}", "DieGapEdit");
                }
                if (!HalconService.TileImgTrans(mat, row, col, out double y, out double x))
                {
                    LogService.Error($"获取机械坐标失败: {matPath}", "DieGapEdit");
                }
                var lensOffset = new Position3D();
                var heightOffset = new Position3D();
                double z = _currentRecipe.WaferUnitInfo.GrabUnitZPosition;
                var camea = SelectedCamera?.GetKey();
                lensOffset = SynthesisService.GetOffsetByKey(SelectedCamera?.GetKey(), SelectLens?.Name, _currentRecipe.WaferUnitInfo.UnitImageCameraKey, _currentRecipe.WaferUnitInfo.UnitImageLensKey);
                heightOffset = SynthesisService.GetOffsetHeighMeasure(SelectedCamera?.GetKey(), SelectLens?.Name);
                if (_pendingPickType.Value== DieGapSiteType.Height)
                {
                    x = x - lensOffset.X- heightOffset.X+ _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.X;
                    y = y - lensOffset.Y- heightOffset.Y+ _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.Y;
                    z = z - heightOffset.Z;
                }
                else
                {
                    x = x - lensOffset.X+ _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.X;
                    y = y - lensOffset.Y+ _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.Y;
                    z = z - lensOffset.Z;
                }
                
                var site = DieGapSiteItem.FromStage(_pendingPickType.Value, x: x, y: y, z: z);
                site.UnitRow = unitRow;
                site.UnitCol = unitCol;

                // ✅ 保存UnitMap坐标中心（用于模板复制到其它Unit）
                site.PickMapRow = (int)Math.Round(row);
                site.PickMapCol = (int)Math.Round(col);

                site.Status = "Picked(UnitMap)";

                Sites.Add(site);
                SelectedSite = site;
                UnitMapDisplayService!.ClearROIs();
                StatusText = $"已添加点位：{_pendingPickType} (row={site.UnitRow}, col={site.UnitCol})";

                // 可选：确认后清空pending，避免重复点“确认添加”
                _pendingPickType = null;
            }
            catch (Exception ex)
            {
                StatusText = $"ConfirmPick异常：{ex.Message}";
            }
        }
        #endregion

        #region 相机/镜头
        [ObservableProperty] private double pixelSize = 0.001;
        [ObservableProperty] private string statusText = string.Empty;
        [ObservableProperty] private string lastMeasureSummary = string.Empty;

        #endregion

        #region 点位列表（测高点/拍照点）

        public ObservableCollection<DieGapSiteItem> Sites { get; set; } = new();

        [ObservableProperty] private DieGapSiteItem? selectedSite;

        partial void OnSelectedSiteChanged(DieGapSiteItem? value)
        {
            if (value?.Image != null)
            {
                CurImageSource = value.Image;
                CurrentImageSourceHint = $"当前图像：点位 - {value.Display}";
                StatusText = $"显示点位图像：{value.Display}";
            }
        }

        [ObservableProperty] private UnitInfo? selectedUnit;

        private void AddHeightPoint()
        {
            if (!CanAddManualPoint(DieGapSiteType.Height, out var reason))
            {
                StatusText = reason;
                return;
            }

            Sites.Add(DieGapSiteItem.FromStage(DieGapSiteType.Height, GetCurrentX(), GetCurrentY(), GetCurrentZ()));
        }

        private void AddCapturePoint()
        {
            if (!CanAddManualPoint(DieGapSiteType.Capture, out var reason))
            {
                StatusText = reason;
                return;
            }
            Sites.Add(DieGapSiteItem.FromStage(DieGapSiteType.Capture, x: GetCurrentX(), y: GetCurrentY(), z: GetCurrentZ()));
        }

        [RelayCommand]
        private void RemoveSelectedSite()
        {
            if (SelectedSite == null)
            {
                StatusText = "未选择点位";
                return;
            }

            var toRemove = SelectedSite;
            Sites.Remove(toRemove);

            SelectedSite = Sites.LastOrDefault();
            StatusText = $"已删除点位：{toRemove.Display}";
        }

        [RelayCommand]
        private void RemoveSite(DieGapSiteItem? site)
        {
            if (site == null) return;

            Sites.Remove(site);
            if (ReferenceEquals(SelectedSite, site))
                SelectedSite = Sites.LastOrDefault();

            StatusText = $"已删除点位：{site.Display}";
        }

        [RelayCommand]
        private void ClearSites()
        {
            Sites.Clear();
            SelectedSite = null;
            StatusText = "已清空点位";
        }

        #endregion

        #region 图像上下文（每张图一组ROI+测试状态）

        public ObservableCollection<DieGapImageContext> CapturedImages { get;} = new();

        [ObservableProperty]
        private DieGapImageContext? selectedImageContext;

        partial void OnSelectedImageContextChanged(DieGapImageContext? value)
        {
            ImageDisplayService?.ClearWindow();
            CurImageSource = value?.FrameData;
            CurrentFrameData = value?.FrameData;
            CurrentImageSourceHint = value == null ? "当前图像：未选择" : $"当前图像：{value.ImageName}";
            LastMeasureSummary = value == null ? "ROI=0" : $"ROI={value.Rois.Count}";
            HideAllROI();
            ImageDisplayService?.ClearROIs();
        }
 
        private DieGapImageContext AddImageContext(FrameData frame, string imageName, string sourceType, string? sourcePath = null)
        {
            var ctx = new DieGapImageContext
            {
                ImageName = imageName,
                FrameData = frame,
                SourceType = sourceType,
                SourcePath = sourcePath
            };

            CapturedImages.Add(ctx);
            SelectedImageContext = ctx;
            return ctx;
        }

        #endregion

        #region 缩略图 + 选择

        public ObservableCollection<ThumbnailImageItem> ThumbnailImages { get; set; } = new();

        [RelayCommand]
        private void SelectThumbnail(ThumbnailImageItem? item)
        {
            SelectedImageContext = item.Context;
            if (item?.Context != null)
            {
                CurrentFrameData = item.Context.FrameData;
                CurrentImageSourceHint = $"当前图像：{item.FileName}";
                StatusText = $"当前大图: {item.FileName}";
                return;
            }

            if (item?.FrameData == null) return;
            SelectedImageContext = null;

            CurrentFrameData = item.FrameData;
            CurImageSource = item.FrameData;
            CurrentImageSourceHint = $"当前图像：缩略图 - {item.FileName}";
            StatusText = $"当前大图: {item.FileName}";
        }

        private void PushThumbnail(FrameData frame, string fileName, int pointIndex, DieGapImageContext? ctx)
        {
            var thumb = ToBitmapSource(frame);
            var item = new ThumbnailImageItem
            {
                FileName = fileName,
                ThumbnailSource = thumb,
                FrameData = frame,
                PointIndex = pointIndex,
                Context = ctx
            };

            if (ThumbnailImages.Count >= MaxPairs)
            {
                ThumbnailImages.RemoveAt(0);
            }
            ThumbnailImages.Add(item);
        }

        private static ImageSource ToBitmapSource(FrameData frame)
        {
            using var bmp = frame.ToBitmap();
            using var ms = new MemoryStream();
            bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Bmp);
            ms.Position = 0;

            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            bi.StreamSource = ms;
            bi.EndInit(); 
            bi.Freeze();
            return bi;
        }

        #endregion

        #region 执行：测高 + Z补偿 + 拍照

        [RelayCommand]
        private void ExecuteCapture()
        {
            if (SelectedCamera == null)
            {
                LogService.Instance.Error($"未选择相机", "DieGap");
                return;
            }

            var heightSites = Sites.Where(s => s.SiteType == DieGapSiteType.Height).ToList();
            var captureSites = Sites.Where(s => s.SiteType == DieGapSiteType.Capture).ToList();

            if (captureSites.Count == 0)
            {
                LogService.Instance.Error($"未添加拍照点", "DieGap");
                return;
            }

            // 1) 测高：取第一个成功测高点
            List<double> heightZ = new List<double>();
            foreach (var hs in heightSites)
            {
                if (!MoveToXYZ(hs.X, hs.Y, hs.Z))
                {
                    hs.Status = "MoveFail";
                    continue;
                }

                if (TryMeasureHeightZ(out var z))
                {
                    heightZ.Add(z);
                    hs.Status = "HeightOK";
                    
                }
                else
                {
                    hs.Status = "HeightFail";
                    return;
                }
                
            }
            for (int i = 0; i < captureSites.Count; i++)
            {
                captureSites[i].Z+=heightZ[i];
            }
            //foreach (var cs in captureSites)
            //{
            //    cs.Z = cs.Z + heightZ.Value;
            //}

            // 3) 拍照
            int idx = 1;
            foreach (var cs in captureSites)
            {
                if (!MoveToXYZ(cs.X, cs.Y, cs.Z))
                {
                    cs.Status = "MoveFail";
                    continue;
                }

                var frame = _cameraService.GetImageByCameraKey(SelectedCamera.GetKey());
                if (frame == null || frame.Data == null)
                {
                    cs.Status = "GrabFail";
                    continue;
                }  

                cs.Image = frame;
                cs.Status = "Captured";

                var imageName = $"P{idx}_{cs.SiteType}_X{cs.X:F3}_Y{cs.Y:F3}";
                var ctx = AddImageContext(frame, imageName, sourceType: "Camera");
                PushThumbnail(frame, imageName, idx, ctx);

                CurrentImageSourceHint = $"当前图像：相机拍照 - {imageName}";
                idx++;
            }

            StatusText = "测高+拍照完成（选缩略图->用左侧工具栏绘制ROI->TEST/RunTest）";
        }

        [RelayCommand]
        private void ExecuteCaptureOne(DieGapSiteItem? site)
        {
            if (site == null) return;
            if (SelectedCamera == null)
            {
                StatusText = "未选择相机";
                return;
            }

            if (!MoveToXYZ(site.X, site.Y, site.Z))
            {
                site.Status = "MoveFail";
                return;
            }

            var frame = _cameraService.GetImageByCameraKey(SelectedCamera.GetKey());
            if (frame == null || frame.Data == null)
            {
                site.Status = "GrabFail";
                return;
            }

            site.Image = frame;
            site.Status = "Captured";

            var imageName = $"One_{site.SiteType}_X{site.X:F3}_Y{site.Y:F3}";
            var ctx = AddImageContext(frame, imageName, sourceType: "Camera");
            PushThumbnail(frame, imageName, ThumbnailImages.Count + 1, ctx);

            StatusText = "单点拍照完成";
        }

        #endregion

        #region ROI绘制（由 ImageOperationView 调用本VM命令）
        [ObservableProperty] private FrameData? curImageSource;

        [ObservableProperty]
        private string currentImageSourceHint = "当前图像：未选择";

        [ObservableProperty] private FrameData? localImageForRoi;
        [ObservableProperty] private string? localImageForRoiPath;

        [ObservableProperty]
        private EdgeSelect _edgeSelect;

        [ObservableProperty]
        private EdgeTransition _edgeTransition;
        [ObservableProperty]
        private int _markRakeElements;
        [ObservableProperty]
        private double _markThreshold;
        [ObservableProperty]
        private CaliperType _markCaliperType;

        private bool EnsureDisplayReady(string when)
        {
            if (SelectedImageContext?.FrameData == null)
            {
                StatusText = $"[{when}] 请先选择一张圖片（縮略圖/外部圖/本地图）";
                return false;
            }

            if (ImageDisplayService == null)
            {
                StatusText = $"[{when}] 圖像顯示控件未就緒（DisplayService为空）";
                return false;
            }

            return true;
        }

        [RelayCommand]
        private void ClearRoi()
        {
            if (SelectedImageContext == null) return;

            SelectedImageContext.Rois.Clear();
            ImageDisplayService?.ClearROIs();
            LastMeasureSummary = "ROI=0";
        }

        [RelayCommand]
        private async Task LoadLocalImageForRoi()
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Image Files|*.bmp;*.png;*.jpg;*.jpeg;*.tif;*.tiff|All Files|*.*"
            };
            if (dlg.ShowDialog() != true) return;

            using var bmp = new Bitmap(dlg.FileName);
            LocalImageForRoi = FrameData.FromBitmap((Bitmap)bmp.Clone());
            LocalImageForRoiPath = dlg.FileName;
            ImageDisplayService.ClearWindow();
            var imageName = $"Local_{Path.GetFileName(dlg.FileName)}";
            var ctx = AddImageContext(LocalImageForRoi, imageName, sourceType: "Local", sourcePath: dlg.FileName);
            PushThumbnail(LocalImageForRoi, imageName, ThumbnailImages.Count + 1, ctx);

            CurrentFrameData = LocalImageForRoi;
            CurrentImageSourceHint = $"当前图像：本地 - {Path.GetFileName(dlg.FileName)}";
            StatusText = $"已加载本地图用于ROI：{dlg.FileName}";

            // ✅ 等待UI完成一次Loaded/布局，让 ImageDisplayView 有机会把 DisplayService TwoWay 回写到 ImageDisplayService
            await Application.Current.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Loaded);
            // ✅ 如果此时仍为空，说明VisionView的 ImageDisplayView 还没被创建（Tab未切换到 VisionView）
            if (ImageDisplayService == null)
            {
                StatusText = "图像已加载，但ROI显示控件尚未初始化：请先切换到【VisionView】页再绘制ROI";
            }
        }  

        [RelayCommand]
        private void ClearLocalImageForRoi()
        {
            LocalImageForRoi = null;
            LocalImageForRoiPath = null;
            CurrentFrameData = null;
            CurrentImageSourceHint = "当前图像：未选择";
            StatusText = "已清除本地缓存（不删除缩略图/上下文）";
        }

        [RelayCommand]
        private void CreateModelROI()
        {
            if (SelectedSite == null)
            {
                MessageBox.Show("请先选点", "Tips:");
                return;
            }
            if (CurrentFrameData == null)
            {
                MessageBox.Show("请先采集一张图片", "Tips:");
            }
            string roiName = $"{SelectedSite?.X + SelectedSite?.Y}-ModelROI";
            foreach (var item in ROILayers.ListROIs)
            {
                if (item.RoiName == roiName)
                {
                    MessageBox.Show("该ROI已存在", "Tips:");
                    return;
                }
            }
            var roi = DrawRotatedRectangle(roiName);
        }

        [RelayCommand]
        private  void DrawRotatedRectangles()
        {
            
            string line1RoiName = $"{SelectedSite?.X+ SelectedSite?.Y}-Line{1}ROI";
            string line2RoiName = $"{SelectedSite?.X + SelectedSite?.Y}-Line{2}ROI";

            foreach (var item in ROILayers.ListROIs)
            {
                if (item.RoiName == line1RoiName || item.RoiName == line2RoiName)
                {
                    MessageBox.Show("该ROI已存在", "Tips:");
                    return;
                }
            }
            var lineRoi1 = DrawRotatedRectangle(line1RoiName);
            var lineRoi2 = DrawRotatedRectangle(line2RoiName);

        }
        private CaliperSave caliper=new CaliperSave();
        [RelayCommand]
        private void ConfirmRoiToFitLine()
        {
            string modelRoiName = $"{SelectedSite?.X + SelectedSite?.Y}-ModelROI";
            string line1RoiName = $"{SelectedSite?.X + SelectedSite?.Y}-Line{1}ROI";
            string line2RoiName = $"{SelectedSite?.X + SelectedSite?.Y}-Line{2}ROI";

            //保存模板
            caliper.IsShapeMode = true;
            string modelExt = caliper.IsShapeMode ? ".shm" : ".ncm";
            string tempelateSavePath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _dieGapOpreation.Name, SelectedSite?.X + SelectedSite?.Y + modelExt);
            string imgPath = Path.Combine(_currentRecipe.RecipeRunningDirPath, _dieGapOpreation.Name, SelectedSite?.X + SelectedSite?.Y + ".bmp"); ;

            //var dir = Directory.GetDirectories(tempelateSavePath);
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeAttachmentPath, _dieGapOpreation.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeAttachmentPath, _dieGapOpreation.Name));
            }
            if (!Directory.Exists(Path.Combine(_currentRecipe.RecipeRunningDirPath, _dieGapOpreation.Name)))
            {
                Directory.CreateDirectory(Path.Combine(_currentRecipe.RecipeRunningDirPath, _dieGapOpreation.Name));
            }
            CurrentFrameData.ToBitmap().Save(imgPath, System.Drawing.Imaging.ImageFormat.Bmp);

            var modelRoi = GetROIByName(modelRoiName);
            var line1Roi = GetROIByName(line1RoiName);
            var line2Roi = GetROIByName(line2RoiName);

            if (modelRoi == null)
            {
                LogService.Error($"{modelRoiName}不存在", "DieGapOpreationEdit");
                return;
            }

            HalconService.CreateShapeModel(imgPath, tempelateSavePath, modelRoi.Region);
            //SelectedMark.FindShapeModelArg.ModelPath = tempelateSavePath;
            //SelectedMark.IsUseShapeModel = true;

            caliper.ToolType = MarkCaliperType;
            caliper.ShapeModeHandlePath = tempelateSavePath;
            caliper.ShapeModeRoi = modelRoi;
           
            if (line1Roi == null || line2Roi == null)
            {
                LogService.Error($"{line1Roi}/{line2Roi}不存在", "DieShiftEdit");
                return;
            }

            RakeParam rake1 = new RakeParam();
            RakeParam rake2 = new RakeParam();
            rake1.RoiItem = line1Roi;
            rake1.RakeInfo.Elements = MarkRakeElements;
            rake1.RakeInfo.Threshold = MarkThreshold;
            rake1.RakeInfo.Select = EdgeSelect;
            rake1.RakeInfo.Transition = EdgeTransition;
            rake2.RoiItem = line2Roi;
            rake2.RakeInfo.Elements = MarkRakeElements;
            rake2.RakeInfo.Threshold = MarkThreshold;
            rake2.RakeInfo.Select = EdgeSelect;
            rake2.RakeInfo.Transition = EdgeTransition;

            caliper.RakeParams.Clear();
            caliper.RakeParams.Add(rake1);
            caliper.RakeParams.Add(rake2);
            
        }

        [RelayCommand]
        private void TestFindCaliper()
        {

            try
            {
                if (CurrentFrameData == null)
                {
                    CurrentFrameData = SelectedCamera?.GrabOne(3000);
                }

                if (CurrentFrameData == null)
                    return;

                if (TryDetectGapByCaliper(CurrentFrameData, out var distMm, out var msg))
                {
                    LogService.Instance.Info($"直线距离计算成功: dis={distMm:F4}");
                }
                else
                {
                    LogService.Instance.Error($"直线距离计算失败: {msg}", "DieGapOpreationEdit");
                }
            }
            finally
            {
                HideAllRoi();
            }
        }
        private bool TryDetectGapByCaliper(FrameData frame, out double distanceMm, out string message)
        {
            distanceMm = 0;
            message = string.Empty;

            var topCaliper = caliper.GetCaliperInfo();
            if (topCaliper == null)
            {
                message = "Caliper参数为空（请先Set/CreateModelROI并Set Caliper）";
                return false;
            }

            if (frame == null || frame.Data == null)
            {
                message = "FrameData为空";
                return false;
            }

            var top = HalconService.GetMarkeLocalgap(frame, topCaliper);
            var pixel_size=_cameraService.GetPixelEquivalentByCameraAndLens(SelectedCamera?.GetKey(), SelectLens?.Name);
            top.x=top.x* pixel_size.X; 
            //top.x= Math.Round(top.x * pixel_size, 4); // 转换为实际距离（mm），并保留4位小数
            // 兼容：如果返回值<=0视为失败（沿用你原先判断）
            if (top.x > 0)
            {
                distanceMm = top.x;
                message = $"直线距离={distanceMm:F4}";
                return true;
            }
            ImageDisplayService.AddTextAnnotation($"测距失败: {top.x:F4}", 100, 100);
            ImageDisplayService.AddContour(top.cont1);
            ImageDisplayService.AddContour(top.cont2);
            message = $"测距失败(返回={top.x:F4})";
            return false;
        }

        [RelayCommand]
        private void ShowAllROI()
        {
            try
            {
                if (ROILayers != null && ImageDisplayService != null)
                {
                    ShowAllRoi();
                }
                
            }
            catch (Exception ex)
            {
                return;
            }
            
        }
        [RelayCommand]
        private void HideAllROI()
        {
            try
            {
                if (ROILayers!=null&&ImageDisplayService!=null)
                {
                    HideAllRoi();
                }
                
            }
            catch (Exception ex)
            {
                return;
            }
            
        }
        private RoiItem GetROIByName(string roiName)
        {
            RoiItem roi = null;
            foreach (var item in ROILayers.ListROIs)
            {
                if (item.RoiName == roiName)
                {
                    roi = item;
                    break;
                }
            }
            return roi;
        }

        #endregion

        #region TEST / RunTest（按  die pair 多行输出）

        public ObservableCollection<DieGapMeasureRow> DieGapResults { get; set; } = new();

        [RelayCommand]
        private void TestCurrent()
        {
            if (!EnsureDisplayReady("TEST")) return;

            var ctx = SelectedImageContext!;
            if (ctx.Rois.Count < 2)
            {
                StatusText = "当前图片ROI少于2个，无法形成die pair";
                return;
            }

            RemoveResultsByImage(ctx.ImageName);

            var rows = ComputeDieEdgesAndPairs(ctx, runType: "TEST");
            foreach (var r in rows) DieGapResults.Add(r);

            RefreshReportSummary();
            StatusText = $"TEST完成：{ctx.ImageName}，输出{rows.Count}条pair结果";
        }

        [RelayCommand]
        private void RunTest()
        {
            if (CapturedImages.Count == 0)
            {
                StatusText = "没有可测试圖片";
                return;
            }

            DieGapResults.Clear();

            foreach (var ctx in CapturedImages)
            {
                if (ctx.FrameData == null)
                    continue;

                if (ctx.Rois.Count < 2)
                {
                    DieGapResults.Add(new DieGapMeasureRow
                    {
                        Time = DateTime.Now,
                        SiteType = "RunTest",
                        PairName = string.Empty,
                        ImageName = ctx.ImageName,
                        RoiCount = ctx.Rois.Count,
                        Result = "NA",
                        Remark = "ROI少于2个"
                    });
                    continue;
                }
                 
                var rows = ComputeDieEdgesAndPairs(ctx, runType: "RunTest");
                foreach (var r in rows) DieGapResults.Add(r);
            }

            RefreshReportSummary();
            StatusText = $"RunTest完成：图片={CapturedImages.Count}，结果行={DieGapResults.Count}";
        }

        private void RemoveResultsByImage(string imageName)
        {
            for (int i = DieGapResults.Count - 1; i >= 0; i--)
            {
                if (string.Equals(DieGapResults[i].ImageName, imageName, StringComparison.OrdinalIgnoreCase))
                {
                    DieGapResults.RemoveAt(i);
                }
            }
        }

        private List<DieGapMeasureRow> ComputeDieEdgesAndPairs(DieGapImageContext ctx, string runType)
        {
            var rois = ctx.Rois
                .Where(r => r != null)
                .OrderBy(r => r.CenterCol)
                .ToList();

            var results = new List<DieGapMeasureRow>();
            for (int i = 0; i < rois.Count - 1; i++)
            {
                var left = rois[i];
                var right = rois[i + 1];

                double dCol = right.CenterCol - left.CenterCol;
                double dRow = right.CenterRow - left.CenterRow;

                double dxMm = dCol * PixelSize;
                double dyMm = dRow * PixelSize;
                double gapMm = Math.Abs(dxMm);

                results.Add(new DieGapMeasureRow
                {
                    Time = DateTime.Now,
                    SiteType = runType,
                    PairName = $"die{i}-die{i + 1}",
                    ImageName = ctx.ImageName,
                    RoiCount = ctx.Rois.Count,
                    GapMm = gapMm,
                    DxMm = dxMm,
                    DyMm = dRow * PixelSize,
                    Result = "OK",
                    Remark = "占位：ROI中心差计算"
                });
            }

            return results;
        }

        #endregion

        #region 清空结果（ROI页按钮）

        [RelayCommand]
        private void ClearResults()
        {
            DieGapResults.Clear();
            ClearAllRoi();
            RefreshReportSummary();
            ThumbnailImages.Clear();
            StatusText = "已清空结果";
        }
        #endregion

        #region 检测/流程/外部图（左侧表格按钮）

        [RelayCommand]
        private void ExecuteDetect()
        {
            StatusText = "检测：请在ROI页使用 TEST/RunTest（当前按钮占位）";
        }
          
        [RelayCommand]
        private void ExecuteDetectOne(DieGapSiteItem? site)
        {
            StatusText = "单点检测：请在ROI页使用 TEST（当前按钮占位）";
        }

        [RelayCommand]
        private void ExecuteFlow()
        {
            // 1) 测高 + 补偿 + 拍照
            ExecuteCapture();

            var captureSites = Sites.Where(s => s.SiteType == DieGapSiteType.Capture).ToList();
            if (captureSites.Count == 0)
            {
                StatusText = "执行流程完成：没有拍照点，无法检测";
                return;
            }

            // 2) 拍照后直接检测，并写入报表
            int okCount = 0;
            int failCount = 0;

            foreach (var cs in captureSites)
            {
                if (cs.Image == null || cs.Image.Data == null)
                {
                    cs.Status = "DetectSkip(NoImage)";
                    DieGapResults.Add(new DieGapMeasureRow
                    {
                        Time = DateTime.Now,
                        SiteType = "FlowDetect",
                        PairName = string.Empty,
                        UnitRow = cs.UnitRow,
                        UnitCol = cs.UnitCol,
                        X = cs.X,
                        Y = cs.Y,
                        Z = cs.Z,
                        ImageName = $"Capture_X{cs.X:F3}_Y{cs.Y:F3}",
                        RoiCount = SelectedImageContext?.Rois?.Count ?? 0,
                        Result = "NA",
                        Remark = "无图像，跳过检测"
                    });
                    failCount++;
                    continue;
                }

                try
                {
                    // 切换显示源（可选，但有助于确保界面与检测一致）
                    CurrentFrameData = cs.Image;

                    if (TryDetectGapByCaliper(cs.Image, out var distMm, out var msg))
                    {
                        cs.Status = cs.Status == "Captured" ? "Captured+Detected" : cs.Status;

                        DieGapResults.Add(new DieGapMeasureRow
                        {
                            Time = DateTime.Now,
                            SiteType = "FlowDetect",
                            PairName = string.Empty,
                            UnitRow = cs.UnitRow,
                            UnitCol = cs.UnitCol,
                            X = cs.X,
                            Y = cs.Y,
                            Z = cs.Z,
                            ImageName = $"Capture_X{cs.X:F3}_Y{cs.Y:F3}",
                            RoiCount = SelectedImageContext?.Rois?.Count ?? 0,
                            GapMm = distMm,
                            DxMm = 0,
                            DyMm = 0,
                            Result = "OK",
                            Remark = msg
                        });

                        okCount++;
                    }
                    else
                    {
                        cs.Status = "DetectFail";

                        DieGapResults.Add(new DieGapMeasureRow
                        {
                            Time = DateTime.Now,
                            SiteType = "FlowDetect",
                            PairName = string.Empty,
                            UnitRow = cs.UnitRow,
                            UnitCol = cs.UnitCol,
                            X = cs.X,
                            Y = cs.Y,
                            Z = cs.Z,
                            ImageName = $"Capture_X{cs.X:F3}_Y{cs.Y:F3}",
                            RoiCount = SelectedImageContext?.Rois?.Count ?? 0,
                            Result = "NG",
                            Remark = msg
                        });

                        failCount++;
                    }
                }
                catch (Exception ex)
                {
                    cs.Status = "DetectFail";

                    DieGapResults.Add(new DieGapMeasureRow
                    {
                        Time = DateTime.Now,
                        SiteType = "FlowDetect",
                        PairName = string.Empty,
                        UnitRow = cs.UnitRow,
                        UnitCol = cs.UnitCol,
                        X = cs.X,
                        Y = cs.Y,
                        Z = cs.Z, 
                        ImageName = $"Capture_X{cs.X:F3}_Y{cs.Y:F3}",
                        RoiCount = SelectedImageContext?.Rois?.Count ?? 0,
                        Result = "NG",
                        Remark = $"检测异常: {ex.Message}"
                    });

                    LogService.Error($"检测失败: {ex.Message}", "DieGapOpreationEdit");
                    failCount++;
                }
            }

            RefreshReportSummary();
            StatusText = $"执行流程完成（测高+补偿+拍照+检测）：OK={okCount} Fail={failCount}";
        }

        public async Task<DieGapRunResponse> RunDieGapFullFlowAsync(
     DieGapRunRequest? request = null,
     CancellationToken cancellationToken = default)
        {
            request ??= new DieGapRunRequest();

            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                // 0) 清理
                if (request.ClearOldResults)
                {
                    // ✅ 结果只对应 Caliper/FlowDetect（不再混用 RunTest 占位算法）
                    DieGapResults.Clear();
                    RefreshReportSummary();
                }

                if (request.ClearOldImages)
                {
                    CapturedImages.Clear();
                    ThumbnailImages.Clear();
                    SelectedImageContext = null;
                    CurImageSource = null;
                    CurrentFrameData = null;
                    CurrentImageSourceHint = "当前图像：未选择";
                }

                cancellationToken.ThrowIfCancellationRequested();

                // 1) 若要求相机抓图+检测：直接跑当前流程 ExecuteFlow()
                if (request.RequireCameraCapture)
                {
                    if (SelectedCamera == null)
                        return DieGapRunResponse.Fail("未选择相机，无法执行相机采图");

                    if (Sites.All(s => s.SiteType != DieGapSiteType.Capture))
                        return DieGapRunResponse.Fail("没有拍照点(Sites中无Capture点)，无法执行相机采图");

                    // Caliper 参数校验：ExecuteFlow 里会调用 TryDetectGapByCaliper
                    if (caliper.GetCaliperInfo() == null)
                        return DieGapRunResponse.Fail("Caliper参数为空：请先完成 CreateModelROI/SetCaliper/Set");

                    await Task.Run(() =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        ExecuteFlow(); // ✅ 测高+补偿+拍照+检测，并写入 DieGapResults
                    }, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    // 2) 不抓图：对已有 CapturedImages 做一次 Caliper 检测并写入报表
                    if (CapturedImages.Count == 0)
                        return DieGapRunResponse.Fail("RequireCameraCapture=false 且 CapturedImages=0：无可检测图片");

                    if (caliper.GetCaliperInfo() == null)
                        return DieGapRunResponse.Fail("Caliper参数为空：请先完成 CreateModelROI/SetCaliper/Set");

                    await Task.Run(() =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        RunCaliperDetectForCapturedImages(cancellationToken);
                    }, cancellationToken).ConfigureAwait(false);
                }

                cancellationToken.ThrowIfCancellationRequested();

                RefreshReportSummary();
                var rows = DieGapResults.ToList();
                return DieGapRunResponse.Ok(rows, StatusText);
            }
            catch (OperationCanceledException)
            {
                StatusText = "DieGap流程已取消";
                return DieGapRunResponse.Fail("已取消");
            }
            catch (Exception ex)
            {
                StatusText = $"DieGap流程异常：{ex.Message}";
                return DieGapRunResponse.Fail(ex.Message, ex);
            }
        }

        /// <summary>
        /// 对现有 CapturedImages 逐张执行 Caliper 测距并写入 DieGapResults（不移动，不抓图）
        /// </summary>
        private void RunCaliperDetectForCapturedImages(CancellationToken cancellationToken)
        {
            int okCount = 0;
            int failCount = 0;

            foreach (var ctx in CapturedImages)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (ctx?.FrameData == null || ctx.FrameData.Data == null)
                {
                    DieGapResults.Add(new DieGapMeasureRow
                    {
                        Time = DateTime.Now,
                        SiteType = "CaliperDetect",
                        PairName = string.Empty,
                        ImageName = ctx?.ImageName ?? string.Empty,
                        RoiCount = ctx?.Rois?.Count ?? 0,
                        Result = "NA",
                        Remark = "FrameData为空，跳过"
                    });
                    failCount++;
                    continue;
                }

                // 可选：同步 UI 当前显示图（如果该接口可能在UI线程调用，建议用 Dispatcher；这里保持最小改动不强制切线程）
                CurrentFrameData = ctx.FrameData;

                if (TryDetectGapByCaliper(ctx.FrameData, out var distMm, out var msg))
                {
                    DieGapResults.Add(new DieGapMeasureRow
                    {
                        Time = DateTime.Now,
                        SiteType = "CaliperDetect",
                        PairName = string.Empty,
                        ImageName = ctx.ImageName,
                        RoiCount = ctx.Rois.Count,
                        GapMm = distMm,
                        Result = "OK",
                        Remark = msg
                    });
                    okCount++;
                }
                else
                {
                    DieGapResults.Add(new DieGapMeasureRow
                    {
                        Time = DateTime.Now,
                        SiteType = "CaliperDetect",
                        PairName = string.Empty,
                        ImageName = ctx.ImageName,
                        RoiCount = ctx.Rois.Count,
                        Result = "NG",
                        Remark = msg
                    });
                    failCount++;
                }
            }

            StatusText = $"Caliper检测完成：OK={okCount} Fail={failCount}";
        }

        [RelayCommand]
        private void LoadExternalImage(DieGapSiteItem? site)
        {
            if (site == null) return;

            var dlg = new OpenFileDialog
            {
                Filter = "Image Files|*.bmp;*.png;*.jpg;*.jpeg;*.tif;*.tiff|All Files|*.*"
            };
            if (dlg.ShowDialog() != true) return;

            using var bmp = new Bitmap(dlg.FileName);
            site.Image = FrameData.FromBitmap((Bitmap)bmp.Clone());
            site.Status = "ExternalLoaded";

            var imageName = $"External_{Path.GetFileName(dlg.FileName)}";
            var ctx = AddImageContext(site.Image, imageName, sourceType: "External", sourcePath: dlg.FileName);
            PushThumbnail(site.Image, imageName, ThumbnailImages.Count + 1, ctx);

            CurrentImageSourceHint = $"当前图像：外部图(点位) - {Path.GetFileName(dlg.FileName)}";
            StatusText = $"已加载外部图: {dlg.FileName}";
        }

        #endregion

        #region Motion/Height helpers（改为调用 IHeightMeasureSensorService.StartOneAcquisition）

        private double GetCurrentX() => _motionService.AxisX?.GetPosition() ?? 0;
        private double GetCurrentY() => _motionService.AxisY?.GetPosition() ?? 0;
        private double GetCurrentZ() => _motionService.AxisZ?.GetPosition() ?? 0;

        private bool MoveToXYZ(double x, double y, double z)
        {
            var pos = new Position3D { X = x, Y = y, Z = z };
            return _motionService.AxesAbsMove3D(pos);
        }

        private bool TryMeasureHeightZ(out double z)
        {
            z = GetCurrentZ();
            double heighBaseValue = SynthesisService.GetHeightMeasureBaseValue();
            if (_heightMeasureSensorService == null)
            {
                LogService.Instance.Error($"heightMeasure:errer IHeightMeasureSensorService", "DieGap");
                return false;
            }

            if (!_heightMeasureSensorService.IsConnected)
            {
                LogService.Instance.Error($"heightMeasure:errer disconnected", "DieGap");
                return false;
            }

            try
            {
                var data = _heightMeasureSensorService.StartOneAcquisition();
                if (data == null)
                {
                    LogService.Instance.Error($"heightMeasure:errer no data", "DieGap");
                    return false;
                }

                // 需求：使用返回list的第一个值作为高度值（其余数据暂不处理）
                if (Math.Abs(heighBaseValue - data.measureValue)>100 )
                {
                    LogService.Instance.Error($"heightMeasure:errer set default value:{data.measureValue}", "DieGap");
                }
                z = (heighBaseValue - data.measureValue) / 1000;
                return true;  
            }
            catch (Exception ex)
            {
                StatusText = $"测高异常：{ex.Message}";
                return false;
            }
        }

        #endregion

        #region WaferMapping（保留原逻辑）

        [ObservableProperty]
        private string waferMappingHint = "未加载";

        [ObservableProperty]
        private DrawWaferMapInfo _waferUnits = new DrawWaferMapInfo();

        //public ObservableCollection<UnitInfo> WaferUnits { get; set; } = new();

        [ObservableProperty]
        private UnitInfo? selectedWaferMapUnit;

        [RelayCommand] 
        private void LoadWaferUnits()
        {
            //WaferUnits.Clear();

            WaferUnits = _currentRecipe?.WaferMapInfo?.GetDrawWaferInfo();
            //if (units == null || units.Count == 0)
            //{
            //    WaferMappingHint = "WaferMapInfo.UnitInfos为空";
            //    return;
            //}

            /*foreach (var u in units.Where(u => u.IsActive))
            {
                WaferUnits.Add(u);
            }*/
            //foreach (var rowUnits in units)
            //{
            //    foreach (var u in rowUnits)
            //    {
            //        if(u.IsActive)
            //        {
            //            WaferUnits.Add(u);

            //        }
            //    }
            //}
            //WaferMappingHint = $"已加载Unit: {WaferUnits.Count}";
        }

        [RelayCommand]
        private void AddHeightPointFromSelectedUnit()
        {
            if (SelectedWaferMapUnit == null)
            {
                StatusText = "未选择Unit";
                return;
            }

            if (!CanAddManualPoint(DieGapSiteType.Height, out var reason))
            {
                StatusText = reason;
                return;
            }

            Sites.Add(DieGapSiteItem.FromStage(
                DieGapSiteType.Height,
                SelectedWaferMapUnit.StagePosition.X,
                SelectedWaferMapUnit.StagePosition.Y,
                GetCurrentZ()));
        }

        private void AddCapturePointFromSelectedUnit()
        {
            if (SelectedWaferMapUnit == null)
            {
                StatusText = "未选择Unit";
                return;
            }

            if (!CanAddManualPoint(DieGapSiteType.Capture, out var reason))
            {
                StatusText = reason;
                return;
            }

            Sites.Add(DieGapSiteItem.FromStage(
                DieGapSiteType.Capture,
                SelectedWaferMapUnit.StagePosition.X,
                SelectedWaferMapUnit.StagePosition.Y,
                GetCurrentZ()));
        }

        // ====== WaferMapping（最后一步）：多选Units ======
        public ObservableCollection<UnitInfo> SelectedWaferMapUnits { get; } = new();

        partial void OnSelectedWaferMapUnitChanged(UnitInfo? value)
        {
            if (value == null) return;

            // 可选：不允许选择 inactive
            if (!value.IsActive)
            {
                StatusText = $"Unit({value.Row},{value.Column})未激活，忽略";
                return;
            }

            // toggle：存在则移除，不存在则加入
            var existing = SelectedWaferMapUnits.FirstOrDefault(u => u.Row == value.Row && u.Column == value.Column);
            if (existing != null)
            {
                SelectedWaferMapUnits.Remove(existing);
                StatusText = $"取消选择Unit: Stage_R={value.Row} C={value.Column}（已选 {SelectedWaferMapUnits.Count}）";
            }
            else
            {
                SelectedWaferMapUnits.Add(value);
                StatusText = $"选择Unit: Stage_R={value.Row} C={value.Column}（已选 {SelectedWaferMapUnits.Count}）";
            }
        }

        [RelayCommand]
        private void ClearSelectedUnits()
        {
            SelectedWaferMapUnits.Clear();
            StatusText = "已清空已选Units";
        }

        #region WaferMapping - Batch by Teach Template (Session Only)

        // teach模板（会话内）
        private bool _hasTeachPickTemplate;
        private int _teachHeightDeltaMapRow;
        private int _teachHeightDeltaMapCol;
        private int _teachCaptureDeltaMapRow;
        private int _teachCaptureDeltaMapCol;

        private bool TryBuildTeachTemplateFromCurrentSites(out string reason)
        {
            reason = string.Empty;

            // 仅取一组：首个 Height + 首个 Capture
            var h = Sites.FirstOrDefault(s => s.SiteType == DieGapSiteType.Height);
            var c = Sites.FirstOrDefault(s => s.SiteType == DieGapSiteType.Capture);

            if (h == null || c == null)
            {
                reason = "Teach点位不完整：Sites里缺少Height或Capture点";
                return false;
            }

            // 要求来自 UnitMap teach（必须记录 PickMapRow/PickMapCol）
            if ((h.PickMapRow == 0 && h.PickMapCol == 0) || (c.PickMapRow == 0 && c.PickMapCol == 0))
            {
                reason = "Teach点位缺少PickMapRow/PickMapCol：请用UnitMap选点并【确认添加】完成Teach";
                return false;
            }

            _teachHeightDeltaMapRow = h.PickMapRow - h.UnitRow;
            _teachHeightDeltaMapCol = h.PickMapCol - h.UnitCol;

            _teachCaptureDeltaMapRow = c.PickMapRow - c.UnitRow;
            _teachCaptureDeltaMapCol = c.PickMapCol - c.UnitCol;

            _hasTeachPickTemplate = true;
            return true;
        }

        /// <summary>
        /// 将 UnitMap(row,col) 转换为 Stage坐标（复用 ConfirmPickOnUnitMap 的offset口径）
        /// </summary>
        private bool TryMapPixelToStage(
            double mapRow,
            double mapCol,
            DieGapSiteType type,
            out Position3D stagePos,
            out string reason)
        {
            stagePos = new Position3D();
            reason = string.Empty;

            if (_currentRecipe == null)
            {
                reason = "_currentRecipe为空：未LoadRecipeData";
                return false;
            }

            if (SelectedCamera == null)
            {
                reason = "未选择相机";
                return false;
            }

            if (SelectLens == null || string.IsNullOrWhiteSpace(SelectLens.Name))
            {
                reason = "未选择镜头(SelectLens为空)";
                return false;
            }

            string matPath = Path.Combine(
                _currentRecipe.RecipeAttachmentPath,
                _currentRecipe.WaferUnitInfo.RecipeMoudelDirectory,
                _currentRecipe.WaferUnitInfo.UnitMatSaveName);

            if (!File.Exists(matPath))
            {
                reason = $"Mat文件不存在: {matPath}";
                return false;
            }

            if (!HalconService.ReadTupele(matPath, out HTuple mat))
            {
                reason = $"Mat读取失败: {matPath}";
                return false;
            }

            if (!HalconService.TileImgTrans(mat, mapRow, mapCol, out double y, out double x))
            {
                reason = $"TileImgTrans失败: row={mapRow}, col={mapCol}";
                return false;
            }

            string cameraKey = SelectedCamera.GetKey();
            string lensKey = SelectLens.Name;

            var lensOffset = SynthesisService.GetOffsetByKey(
                cameraKey,
                lensKey,
                _currentRecipe.WaferUnitInfo.UnitImageCameraKey,
                _currentRecipe.WaferUnitInfo.UnitImageLensKey);

            var heightOffset = SynthesisService.GetOffsetHeighMeasure(cameraKey, lensKey);

            double z = _currentRecipe.WaferUnitInfo.GrabUnitZPosition;

            if (type == DieGapSiteType.Height)
            {
                x = x - lensOffset.X - heightOffset.X + _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.X;
                y = y - lensOffset.Y - heightOffset.Y + _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.Y;
                z = z - heightOffset.Z;
            }
            else
            {
                x = x - lensOffset.X + _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.X;
                y = y - lensOffset.Y + _currentRecipe.WaferOffsetAlignmentByMark.NowWaferOffset.Y;
                z = z - lensOffset.Z;
            }

            stagePos = new Position3D { X = x, Y = y, Z = z };
            return true;
        }

        private bool TryGenerateSitesForSelectedUnitsFromTeachTemplate(out string reason)
        {
            reason = string.Empty;

            // 1) 模板准备（会话内只需要生成一次）
            if (!_hasTeachPickTemplate && !TryBuildTeachTemplateFromCurrentSites(out reason))
                return false;

            // 2) 必须选择 unit
            if (SelectedWaferMapUnits.Count == 0)
            {
                reason = "未选择任何Unit";
                return false;
            }

            // 3) 用 teach 模板生成本次 batch 的 Sites（清掉原 teach Sites，避免混在一起）
            Sites.Clear();

            foreach (var u in SelectedWaferMapUnits.Where(x => x.IsActive))
            {
                int unitRow = u.Row;
                int unitCol = u.Column;

                // Height
                int hRow = unitRow + _teachHeightDeltaMapRow;
                int hCol = unitCol + _teachHeightDeltaMapCol;

                if (!TryMapPixelToStage(hRow, hCol, DieGapSiteType.Height, out var hStage, out var hErr))
                {
                    reason = $"Unit({unitRow},{unitCol}) Height坐标换算失败: {hErr}";
                    return false;
                }

                var heightSite = DieGapSiteItem.FromStage(DieGapSiteType.Height, hStage.X, hStage.Y, hStage.Z);
                heightSite.UnitRow = unitRow;
                heightSite.UnitCol = unitCol;
                heightSite.PickMapRow = hRow;
                heightSite.PickMapCol = hCol;
                heightSite.Status = "Batch(FromTeachTemplate)";
                Sites.Add(heightSite);

                // Capture
                int cRow = unitRow + _teachCaptureDeltaMapRow;
                int cCol = unitCol + _teachCaptureDeltaMapCol;

                if (!TryMapPixelToStage(cRow, cCol, DieGapSiteType.Capture, out var cStage, out var cErr))
                {
                    reason = $"Unit({unitRow},{unitCol}) Capture坐标换算失败: {cErr}";
                    return false;
                }

                var captureSite = DieGapSiteItem.FromStage(DieGapSiteType.Capture, cStage.X, cStage.Y, cStage.Z);
                captureSite.UnitRow = unitRow;
                captureSite.UnitCol = unitCol;
                captureSite.PickMapRow = cRow;
                captureSite.PickMapCol = cCol;
                captureSite.Status = "Batch(FromTeachTemplate)";
                Sites.Add(captureSite);
            }

            return true;
        }

        [RelayCommand]
        private void ExecuteBatchForSelectedUnits()
        {
            // 0) teach的卡尺必须存在（复用你当前 caliper 字段）
            if (caliper.GetCaliperInfo() == null)
            {
                StatusText = "Caliper参数为空：请先完成单Unit Teach（ConfirmRoiToFitLine）";
                return;
            }

            // 1) 生成 batch Sites（每个 unit 两个点：Height+Capture）
            if (!TryGenerateSitesForSelectedUnitsFromTeachTemplate(out var reason))
            {
                StatusText = $"批量点位生成失败：{reason}";
                return;
            }

            if (SelectedCamera == null)
            {
                StatusText = "未选择相机"; 
                return;
            }
            
            // 2) 清理旧结果/旧图片（可按需求保留，这里按“批量一次一份结果”）
            DieGapResults.Clear();
            RefreshReportSummary();

            CapturedImages.Clear();
            ThumbnailImages.Clear();
            SelectedImageContext = null;

            // 3) 按 unit 闭环执行：测高->补偿->拍照->测量
            var groups = Sites
                .GroupBy(s => (s.UnitRow, s.UnitCol))
                .OrderBy(g => g.Key.UnitRow)
                .ThenBy(g => g.Key.UnitCol)
                .ToList();

            int ok = 0, ng = 0;

            foreach (var g in groups)
            {
                var h = g.FirstOrDefault(x => x.SiteType == DieGapSiteType.Height);
                var c = g.FirstOrDefault(x => x.SiteType == DieGapSiteType.Capture);

                if (h == null || c == null)
                {
                    ng++;
                    DieGapResults.Add(new DieGapMeasureRow
                    {
                        Time = DateTime.Now,
                        SiteType = "BatchFlow",
                        UnitRow = g.Key.UnitRow,
                        UnitCol = g.Key.UnitCol,
                        Result = "NG",
                        Remark = "缺少Height/Capture点"
                    });
                    continue;
                }

                // Height
                if (!MoveToXYZ(h.X, h.Y, h.Z))
                {
                    ng++;
                    DieGapResults.Add(new DieGapMeasureRow
                    {
                        Time = DateTime.Now,
                        SiteType = "BatchFlow",
                        UnitRow = h.UnitRow,
                        UnitCol = h.UnitCol,
                        X = h.X,
                        Y = h.Y,
                        Z = h.Z,
                        Result = "NG",
                        Remark = "Height点移动失败"
                    });
                    continue;
                }

                if (!TryMeasureHeightZ(out var dz))
                {
                    ng++;
                    DieGapResults.Add(new DieGapMeasureRow
                    {
                        Time = DateTime.Now,
                        SiteType = "BatchFlow",
                        UnitRow = h.UnitRow,
                        UnitCol = h.UnitCol,
                        X = h.X,
                        Y = h.Y,
                        Z = h.Z,
                        Result = "NG",
                        Remark = "测高失败"
                    });
                    continue;
                }

                // Capture (Z补偿)
                c.Z += dz;

                if (!MoveToXYZ(c.X, c.Y, c.Z))
                {
                    ng++;
                    DieGapResults.Add(new DieGapMeasureRow
                    {
                        Time = DateTime.Now,
                        SiteType = "BatchFlow",
                        UnitRow = c.UnitRow,
                        UnitCol = c.UnitCol,
                        X = c.X,
                        Y = c.Y,
                        Z = c.Z,
                        Result = "NG",
                        Remark = "Capture点移动失败"
                    });
                    continue;
                }

                var frame = _cameraService.GetImageByCameraKey(SelectedCamera.GetKey());
                if (frame == null || frame.Data == null)
                {
                    ng++;
                    DieGapResults.Add(new DieGapMeasureRow
                    {
                        Time = DateTime.Now,
                        SiteType = "BatchFlow",
                        UnitRow = c.UnitRow,
                        UnitCol = c.UnitCol,
                        X = c.X,
                        Y = c.Y,
                        Z = c.Z,
                        Result = "NG",
                        Remark = "拍照失败"
                    });
                    continue;
                }

                c.Image = frame;

                var imageName = $"U{c.UnitRow}_{c.UnitCol}_X{c.X:F3}_Y{c.Y:F3}";
                var ctx = AddImageContext(frame, imageName, sourceType: "Camera");
                PushThumbnail(frame, imageName, ThumbnailImages.Count + 1, ctx);
                CurrentFrameData = frame;

                if (TryDetectGapByCaliper(frame, out var distMm, out var msg))
                {
                    ok++;
                    DieGapResults.Add(new DieGapMeasureRow
                    {
                        Time = DateTime.Now,
                        SiteType = "BatchFlow",
                        UnitRow = c.UnitRow,
                        UnitCol = c.UnitCol,
                        X = c.X,
                        Y = c.Y,
                        Z = c.Z,
                        ImageName = imageName,
                        GapMm = distMm,
                        Result = "OK",
                        Remark = msg
                    });
                }
                else
                {
                    ng++;
                    DieGapResults.Add(new DieGapMeasureRow
                    {
                        Time = DateTime.Now,
                        SiteType = "BatchFlow",
                        UnitRow = c.UnitRow,
                        UnitCol = c.UnitCol,
                        X = c.X,
                        Y = c.Y,
                        Z = c.Z,
                        ImageName = imageName,
                        Result = "NG",
                        Remark = msg
                    });
                }
            }

            RefreshReportSummary();
            StatusText = $"批量执行完成：OK={ok} NG={ng} Units={groups.Count}";
        }

        #endregion
        #endregion

        #region 报表/导出

        [ObservableProperty]
        private string reportSummary = "报表：无数据";

        private void RefreshReportSummary()
        {
            int total = DieGapResults.Count;
            int ok = DieGapResults.Count(r => string.Equals(r.Result, "OK", StringComparison.OrdinalIgnoreCase));
            int ng = DieGapResults.Count(r => string.Equals(r.Result, "NG", StringComparison.OrdinalIgnoreCase));
            ReportSummary = $"报表：Total={total}  OK={ok}  NG={ng}";
        }

        [RelayCommand]
        private void ClearReport()
        {
            DieGapResults.Clear();
            RefreshReportSummary();
            StatusText = "报表已清空";
        }

        [RelayCommand]
        private void ExportXls()
        {
            if (DieGapResults.Count == 0)
            {
                StatusText = "无报表数据可导出";
                return;
            }

            var dlg = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv",
                FileName = $"DieGapReport_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
            };
            if (dlg.ShowDialog() != true) return;

            var sb = new StringBuilder();
            sb.AppendLine("Time,Type,Pair,Stage_R,C,Stage_X,Stage_Y,Stage_Z,Image,RoiCount,Gap(mm),Dx(mm),Dy(mm),Result,Remark");
            foreach (var r in DieGapResults)
            {
                sb.AppendLine($"{r.Time:HH:mm:ss},{r.SiteType},{EscapeCsv(r.PairName)},{r.UnitRow},{r.UnitCol},{r.X:F3},{r.Y:F3},{r.Z:F3}," +
                              $"{EscapeCsv(r.ImageName)},{r.RoiCount},{r.GapMm:F6},{r.DxMm:F6},{r.DyMm:F6},{r.Result},{EscapeCsv(r.Remark)}");
            }

            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
            StatusText = $"报表已导出: {dlg.FileName}";
        }

        private static string EscapeCsv(string? s)
        {
            s ??= string.Empty;
            if (s.Contains(',') || s.Contains('"'))
            {
                return $"\"{s.Replace("\"", "\"\"")}\"";
            }
            return s;
        }

        public void LoadedView(object sender, RoutedEventArgs e)
        {
            
        }

        #endregion
    }

    public sealed class DieGapRunRequest
    {
        /// <summary>是否需要执行相机测高+拍照（否则仅对现有 CapturedImages 执行 RunTest）</summary>
        public bool RequireCameraCapture { get; init; } = true;

        /// <summary>执行前清空旧结果</summary>
        public bool ClearOldResults { get; init; } = true;

        /// <summary>执行前清空旧图片/缩略图/上下文</summary>
        public bool ClearOldImages { get; init; } = false;
    }

    public sealed class DieGapRunResponse
    {
        public bool Success { get; init; }
        public string Message { get; init; } = string.Empty;
        public Exception? Exception { get; init; }
        public IReadOnlyList<DieGapMeasureRow> Rows { get; init; } = Array.Empty<DieGapMeasureRow>();

        public static DieGapRunResponse Ok(IReadOnlyList<DieGapMeasureRow> rows, string message = "OK")
            => new() { Success = true, Message = message, Rows = rows };

        public static DieGapRunResponse Fail(string message, Exception? ex = null)
            => new() { Success = false, Message = message, Exception = ex, Rows = Array.Empty<DieGapMeasureRow>() };
    }

    public enum DieGapSiteType { Height, Capture }

    public partial class DieGapSiteItem : ObservableObject
    {
        [ObservableProperty] private DieGapSiteType siteType;
        [ObservableProperty] private double x;
        [ObservableProperty] private double y;
        [ObservableProperty] private double z;
        [ObservableProperty] private string status = "Idle";
        [ObservableProperty] private FrameData? image;

        [ObservableProperty] private int unitRow;
        [ObservableProperty] private int unitCol;
        public string Display => $"{SiteType} Stage_X={X:F3} Stage_Y={Y:F3} Stage_Z={Z:F3}";

        public static DieGapSiteItem FromStage(DieGapSiteType type, double x, double y, double z)
        {
            return new DieGapSiteItem { SiteType = type, X = x, Y = y, Z = z };
        }

        /// <summary>UnitMap(Tile图)坐标系下的选点row（像素/格点坐标）</summary>
        [ObservableProperty] private int pickMapRow;

        /// <summary>UnitMap(Tile图)坐标系下的选点col（像素/格点坐标）</summary>
        [ObservableProperty] private int pickMapCol;
    }

    public sealed partial class DieGapImageContext : ObservableObject
    {
        [ObservableProperty] private string imageName = string.Empty;
        [ObservableProperty] private FrameData? frameData;

        [ObservableProperty] private string sourceType = string.Empty; // Camera/Local/External
        [ObservableProperty] private string? sourcePath;

        public ObservableCollection<RoiItem> Rois { get; } = new();
    }

    public sealed class ThumbnailImageItem
    {
        public string FileName { get; set; } = string.Empty;
        public ImageSource? ThumbnailSource { get; set; }
        public FrameData? FrameData { get; set; }
        public int PointIndex { get; set; }

        public DieGapImageContext? Context { get; set; }
    }

    public sealed class DieGapMeasureRow
    {
        public DateTime Time { get; set; } = DateTime.Now;

        public string SiteType { get; set; } = string.Empty;

        public string PairName { get; set; } = string.Empty;

        public int UnitRow { get; set; }
        public int UnitCol { get; set; }

        public double X { get; set; }
        public double Y { get; set; }
        public double Z { get; set; }

        public string ImageName { get; set; } = string.Empty;

        public int RoiCount { get; set; }
        public double GapMm { get; set; }
        public double DxMm { get; set; }
        public double DyMm { get; set; }

        public string Result { get; set; } = "NA";
        public string Remark { get; set; } = string.Empty;
    }
    }

























