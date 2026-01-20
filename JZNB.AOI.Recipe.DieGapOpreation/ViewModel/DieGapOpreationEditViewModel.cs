using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.Model.UIInteraction;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Path = System.IO.Path;

namespace JZNB.AOI.Recipe.DieGapOpreation.ViewModel
{
    public partial class DieGapOpreationEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        private const int MaxPoints = 6;

        private readonly ICameraService _cameraService;
        private readonly IMotionService _motionService;

        private MeasureRecipe? _currentRecipe;

        public event Action<MeasureRecipe>? SaveRecipeDataEvent;

        public DieGapOpreationEditViewModel()
        {
            _cameraService = NavContainer.NavService.Services?.GetRequiredService<ICameraService>();
            _motionService = NavContainer.NavService.Services?.GetRequiredService<IMotionService>();

            StatusText = "就绪";
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe) => _currentRecipe = recipe;

        public bool SaveRecipeData()
        {
            if (_currentRecipe == null) return false;
            SaveRecipeDataEvent?.Invoke(_currentRecipe);
            return true;
        }

        public bool RunTeach() => true;
        public bool CancelTeach() => true;

        public void UnLoadedView(object sender, System.Windows.RoutedEventArgs e) => SaveRecipeData();

        #region ImageDisplay(新) - 直接绑定控件服务接口

        /// <summary>
        /// 由 `ImageDisplayView.DisplayService` 通过 XAML TwoWay 绑定回写。
        /// VM 通过它直接调用绘制ROI/清除ROI/叠加显示等。
        /// </summary>
        [ObservableProperty]
        private IImageDisplayInterface? imageDisplayService;

        #endregion

        #region UnitMap

        [ObservableProperty] private string unitMapLoadHint = string.Empty;
        [ObservableProperty] private FrameData? unitMapImageSource;

        [RelayCommand]
        private void LoadUnitMapFromWaferInfo()
        {
            if (_currentRecipe?.WaferMapInfo == null)
            {
                UnitMapLoadHint = "WaferMapInfo为空";
                StatusText = "加载UnitMap失败";
                return;
            }

            var waferMapInfo = _currentRecipe.WaferMapInfo;
            string dir = Path.Combine(_currentRecipe.RecipeAttachmentPath, waferMapInfo.Name);
            Directory.CreateDirectory(dir);

            string imagePath = Path.Combine(dir, waferMapInfo.UnitMapSaveName);
            if (!File.Exists(imagePath))
            {
                UnitMapLoadHint = $"未找到：{waferMapInfo.UnitMapSaveName}";
                StatusText = $"加载UnitMap失败：{imagePath}";
                return;
            }

            using (var bmp = new Bitmap(imagePath))
            {
                UnitMapImageSource = FrameData.FromBitmap((Bitmap)bmp.Clone());
            }

            waferMapInfo.UnitImagePath = imagePath;

            UnitMapLoadHint = $"已加载：{waferMapInfo.UnitMapSaveName}";
            StatusText = "UnitMap加载成功（请选点）";
        }

        #endregion

        #region 相机/镜头

        [ObservableProperty] private ICamera? selectedCamera;
        [ObservableProperty] private LensConfig? selectedLens;
        [ObservableProperty] private ObservableCollection<LensConfig> lens = new();

        [ObservableProperty] private double pixelSize = 0.001;
        [ObservableProperty] private string statusText = string.Empty;
        [ObservableProperty] private string lastMeasureSummary = string.Empty;

        #endregion

        #region 选点列表（测高点/拍照点）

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

        [RelayCommand]
        private void AddHeightPoint()
        {
            if (Sites.Count >= MaxPoints)
            {
                StatusText = $"最多{MaxPoints}个点位";
                return;
            }

            Sites.Add(DieGapSiteItem.FromStage(DieGapSiteType.Height, GetCurrentX(), GetCurrentY(), GetCurrentZ()));
        }

        [RelayCommand]
        private void AddCapturePoint()
        {
            if (Sites.Count >= MaxPoints)
            {
                StatusText = $"最多{MaxPoints}个点位";
                return;
            }

            Sites.Add(DieGapSiteItem.FromStage(DieGapSiteType.Capture, GetCurrentX(), GetCurrentY(), GetCurrentZ()));
        }

        [RelayCommand]
        private void ClearSites()
        {
            Sites.Clear();
            SelectedSite = null;
            StatusText = "已清空点位";
        }

        #endregion

        #region 6张缩略图 + 选择

        public ObservableCollection<ThumbnailImageItem> ThumbnailImages { get; set; } = new();

        [RelayCommand]
        private void SelectThumbnail(ThumbnailImageItem? item)
        {
            if (item?.FrameData == null) return;
            CurImageSource = item.FrameData;
            CurrentImageSourceHint = $"当前图像：缩略图 - {item.FileName}";
            StatusText = $"当前大图: {item.FileName}";
        }

        private void PushThumbnail(FrameData frame, string fileName, int pointIndex)
        {
            var thumb = ToBitmapSource(frame);
            var item = new ThumbnailImageItem
            {
                FileName = fileName,
                ThumbnailSource = thumb,
                FrameData = frame,
                PointIndex = pointIndex
            };

            if (ThumbnailImages.Count >= MaxPoints)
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
                StatusText = "未选择相机";
                return;
            }

            var heightSites = Sites.Where(s => s.SiteType == DieGapSiteType.Height).ToList();
            var captureSites = Sites.Where(s => s.SiteType == DieGapSiteType.Capture).ToList();

            if (captureSites.Count == 0)
            {
                StatusText = "没有拍照点";
                return;
            }

            double? heightZ = null;
            foreach (var hs in heightSites)
            {
                if (!MoveToXYZ(hs.X, hs.Y, hs.Z))
                {
                    hs.Status = "MoveFail";
                    continue;
                }

                if (TryMeasureHeightZ(out var z))
                {
                    heightZ = z;
                    hs.Z = z;
                    hs.Status = "HeightOK";
                    break;
                }

                hs.Status = "HeightFail";
            }

            if (heightZ.HasValue)
            {
                foreach (var cs in captureSites)
                {
                    cs.Z = heightZ.Value;
                }
            }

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

                var fileName = $"P{idx}_{cs.SiteType}_X{cs.X:F3}_Y{cs.Y:F3}";
                PushThumbnail(frame, fileName, idx);

                CurImageSource = frame;
                CurrentImageSourceHint = $"当前图像：相机拍照 - {fileName}";
                idx++;
            }

            StatusText = "测高+拍照完成（点击缩略图切换大图，绘制ROI）";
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
            CurImageSource = frame;

            PushThumbnail(frame, $"One_{site.SiteType}_X{site.X:F3}_Y{site.Y:F3}", ThumbnailImages.Count + 1);
            StatusText = "单点拍照完成";
        }

        #endregion

        #region ROI绘制/结果（新：直接调用 ImageDisplayService）

        [ObservableProperty] private FrameData? curImageSource;

        public ObservableCollection<RoiItem> RoiList { get; set; } = new();
        public ObservableCollection<DieGapMeasureRow> DieGapResults { get; set; } = new();

        private bool EnsureDisplayReady()
        {
            if (CurImageSource == null)
            {
                StatusText = "请先选择点位图像/点击缩略图";
                return false;
            }

            if (ImageDisplayService == null)
            {
                StatusText = "图像显示控件未就绪（DisplayService为空）";
                return false;
            }

            return true;
        }
        [RelayCommand]
        private void ClearRoi()
        {
            RoiList.Clear();
            ImageDisplayService?.ClearROIs();
            LastMeasureSummary = "ROI=0";
        }

        [RelayCommand]
        private void ClearResults()
        {
            DieGapResults.Clear();
            RefreshReportSummary();
        }

        // 当前大图来源提示（ROI页显示）
        [ObservableProperty]
        private string currentImageSourceHint = "当前图像：未选择";

        // ROI页从本地加载的图（便于清除/回退）
        [ObservableProperty]
        private FrameData? localImageForRoi;

        // 记录本地图路径（用于提示/报表/追溯）
        [ObservableProperty]
        private string? localImageForRoiPath;

        [RelayCommand]
        private void LoadLocalImageForRoi()
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Image Files|*.bmp;*.png;*.jpg;*.jpeg;*.tif;*.tiff|All Files|*.*"
            };
            if (dlg.ShowDialog() != true) return;

            using var bmp = new Bitmap(dlg.FileName);
            LocalImageForRoi = FrameData.FromBitmap((Bitmap)bmp.Clone());
            LocalImageForRoiPath = dlg.FileName;

            // 设为当前大图（后续绘制ROI直接基于 CurImageSource）
            CurImageSource = LocalImageForRoi;

            // 可选：加载本地图也进入缩略图列表，便于切换回看
            PushThumbnail(LocalImageForRoi, $"Local_{Path.GetFileName(dlg.FileName)}", ThumbnailImages.Count + 1);

            CurrentImageSourceHint = $"当前图像：本地 - {Path.GetFileName(dlg.FileName)}";
            StatusText = $"已加载本地图用于ROI：{dlg.FileName}";
        }

        [RelayCommand]
        private void ClearLocalImageForRoi()
        {
            LocalImageForRoi = null;
            LocalImageForRoiPath = null;

            // 不强制清 CurImageSource（避免误清掉用户正在看拍照图）
            // 如果当前正好显示的是本地图，则清掉当前大图
            if (CurImageSource != null && ReferenceEquals(CurImageSource, LocalImageForRoi))
            {
                CurImageSource = null;
            }

            CurrentImageSourceHint = "当前图像：未选择";
            StatusText = "已清除本地图（不影响点位拍照图）";
        }

        #endregion

        #region 检测/流程/外部图（补齐XAML引用的命令）

        [RelayCommand]
        private void ExecuteDetect()
        {
            // TODO: 接入真实DieGap算法
            StatusText = "检测：待接入算法";
        }

        [RelayCommand]
        private void ExecuteDetectOne(DieGapSiteItem? site)
        {
            if (site == null) return;
            // TODO: 同上
            StatusText = "单点检测：待接入算法";
        }

        [RelayCommand]
        private void ExecuteFlow()
        {
            ExecuteCapture();
            ExecuteDetect();
            StatusText = "执行流程完成（当前：测高+拍照；检测待接入）";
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
            CurImageSource = site.Image;

            PushThumbnail(site.Image, $"External_{Path.GetFileName(dlg.FileName)}", ThumbnailImages.Count + 1);
            StatusText = $"已加载外部图: {dlg.FileName}";


            CurImageSource = site.Image;
            CurrentImageSourceHint = $"当前图像：外部图(点位) - {Path.GetFileName(dlg.FileName)}";
        }

        #endregion

        #region Motion/Height helpers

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
            return true;
        }

        #endregion

        #region WaferMapping（原逻辑保留）

        [ObservableProperty]
        private string waferMappingHint = "未加载";

        public ObservableCollection<UnitInfo> WaferUnits { get; set; } = new();

        [ObservableProperty]
        private UnitInfo? selectedWaferMapUnit;

        [RelayCommand]
        private void LoadWaferUnits()
        {
            WaferUnits.Clear();

            var units = _currentRecipe?.WaferMapInfo?.UnitInfos;
            if (units == null || units.Count == 0)
            {
                WaferMappingHint = "WaferMapInfo.UnitInfos为空";
                return;
            }

            foreach (var u in units.Where(u => u.IsActive))
            {
                WaferUnits.Add(u);
            }

            WaferMappingHint = $"已加载Unit: {WaferUnits.Count}";
        }

        [RelayCommand]
        private void AddHeightPointFromSelectedUnit()
        {
            if (SelectedWaferMapUnit == null)
            {
                StatusText = "未选择Unit";
                return;
            }
            if (Sites.Count >= MaxPoints)
            {
                StatusText = $"最多{MaxPoints}个点位";
                return;
            }

            Sites.Add(DieGapSiteItem.FromStage(
                DieGapSiteType.Height,
                SelectedWaferMapUnit.StagePosition.X,
                SelectedWaferMapUnit.StagePosition.Y,
                GetCurrentZ()));
        }

        [RelayCommand]
        private void AddCapturePointFromSelectedUnit()
        {
            if (SelectedWaferMapUnit == null)
            {
                StatusText = "未选择Unit";
                return;
            }
            if (Sites.Count >= MaxPoints)
            {
                StatusText = $"最多{MaxPoints}个点位";
                return;
            }

            Sites.Add(DieGapSiteItem.FromStage(
                DieGapSiteType.Capture,
                SelectedWaferMapUnit.StagePosition.X,
                SelectedWaferMapUnit.StagePosition.Y,
                GetCurrentZ()));
        }

        [RelayCommand]
        private void ExecuteCaptureForSelectedUnits()
        {
            ExecuteCapture();
        }

        [RelayCommand]
        private void ExecuteFlowForSelectedUnits()
        {
            ExecuteFlow();
        }

        #endregion

        #region 结果输出/报表生成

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
            sb.AppendLine("Time,Type,R,C,X,Y,Z,Image,RoiCount,Gap(mm),Dx(mm),Dy(mm),Result,Remark");

            foreach (var r in DieGapResults)
            {
                sb.AppendLine($"{r.Time:HH:mm:ss},{r.SiteType},{r.UnitRow},{r.UnitCol},{r.X:F3},{r.Y:F3},{r.Z:F3}," +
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

        #endregion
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

        // 兼容你XAML里 DataGrid 的 R/C 列（之前VM里没提供会导致绑定报错）
        [ObservableProperty] private int unitRow;
        [ObservableProperty] private int unitCol;

        public string Display => $"{SiteType} X={X:F3} Y={Y:F3} Z={Z:F3}";

        public static DieGapSiteItem FromStage(DieGapSiteType type, double x, double y, double z)
        {
            return new DieGapSiteItem { SiteType = type, X = x, Y = y, Z = z };
        }
    }

    public sealed class ThumbnailImageItem
    {
        public string FileName { get; set; } = string.Empty;
        public ImageSource? ThumbnailSource { get; set; }
        public FrameData? FrameData { get; set; }
        public int PointIndex { get; set; }
    }

    public sealed class DieGapMeasureRow
    {
        public DateTime Time { get; set; } = DateTime.Now;

        public string SiteType { get; set; } = string.Empty;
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


