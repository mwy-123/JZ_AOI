using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Globals.Camera.Bopixels;
using JZNB.AOI.Globals.Light;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Light;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Application = System.Windows.Application;
using MessageBox = System.Windows.MessageBox;

namespace JZNB.AOI.Controls.ViewModels.Camera
{
    /// <summary>
    /// 相机视图模型
    /// </summary>
    public partial class CameraViewModel : ViewModelBase, IDisposable
    {
        #region 私有字段

        private readonly Dispatcher dispatcher;
        private bool disposed;
        private readonly object imageLock = new();
        private volatile bool isProcessingFrame;
        private int roiNameCounter = 0;

        #endregion

        #region 服务

        private readonly ICameraService? CameraService;



        private ILightService lightService;

        public ILightService LightService
        {
            get 
            {
                if (lightService == null)
                {
                    lightService = NavService.Services?.GetService<ILightService>();
                }
                return lightService;
            }
            set { lightService = value;  OnPropertyChanged(); }
        }


        #endregion

        public string LogSource => "CameraViewModel";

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
                }
            }
        }

        /// <summary>
        /// 当前选择的光源
        /// </summary>
        [ObservableProperty]
        private RedLightController selectLightTable;

        [ObservableProperty]
        private bool currentCameraIsConnected;

        [ObservableProperty]
        private FrameData? currentFrameData;

        [ObservableProperty]
        private string statusText = "未连接";

        [ObservableProperty]
        private ulong frameCount;

        [ObservableProperty]
        private int frameCountForFps;

        [ObservableProperty]
        private int roiCounter;

        [ObservableProperty]
        private bool isBusy;

        #endregion

        #region 光源相关属性
        /// <summary>
        /// 是否开启
        /// </summary>
        [ObservableProperty]
        private bool isLightOn;

        /// <summary>
        /// 亮度值
        /// </summary>
        [ObservableProperty]
        private int intensity;

        [ObservableProperty]
        private bool isNormallyOnMode;

        [ObservableProperty]
        private bool isTriggerMode;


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

        #region ROI相关属性

        [ObservableProperty]
        private RoiType currentRoiType = RoiType.None;

        [ObservableProperty]
        private ObservableCollection<RoiItem> roiList = new();

        [ObservableProperty]
        private RoiItem? selectedRoi;

        [ObservableProperty]
        private bool isDrawingRoi;

        /// <summary>
        /// 保存路径
        /// </summary>
        [ObservableProperty]
        private string templateSavePath = "";

        /// <summary>
        /// 当前绘制请求ID
        /// </summary>
        private Guid? currentDrawRequestId;

        #endregion

        #region 枚举源

        public Array TriggerModes => Enum.GetValues(typeof(TriggerMode));
        public Array TriggerSources => Enum.GetValues(typeof(TriggerSource));
        public Array TriggerActivations => Enum.GetValues(typeof(TriggerActivation));
        public Array RoiTypes => Enum.GetValues(typeof(RoiType));

        public ObservableCollection<string> HardwareTriggerPorts { get; } = new()
        {
            "IIN11", "IIN12", "IIN13", "IIN14", "IIN21", "IIN22", "IIN23", "IIN24"
        };

        #endregion

        #region 构造函数

        public CameraViewModel()
        {
            dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

            CameraService = NavService.Services?.GetRequiredService<ICameraService>();

            if (CameraService != null)
            {
                CameraService.CameraAdded += OnCameraAdded;
                CameraService.CameraRemoved += OnCameraRemoved;
                CameraService.GlobalFrameArrived += OnGlobalFrameArrived;
                CameraService.GlobalErrorOccurred += OnGlobalErrorOccurred;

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

            // 注册消息接收 - ROI绘制完成
            RegisterMessages();
        }

        /// <summary>
        /// 注册消息处理
        /// </summary>
        private void RegisterMessages()
        {
            // 订阅ROI绘制完成消息
            WeakReferenceMessenger.Default.Register<RoiDrawCompletedMessage, string>(
                this,
                Commons.TOKEN_DRAW_ROI_COMPLETED,
                (recipient, message) =>
                {
                    dispatcher.Invoke(() => HandleRoiDrawCompleted(message.Value));
                });
        }

        /// <summary>
        /// 处理ROI绘制完成
        /// </summary>
        private void HandleRoiDrawCompleted(RoiDrawResult result)
        {
            try
            {
                // 验证请求ID匹配
                if (result.SourceId != LogSource)
                {
                    LogService.Instance.Debug(
    $"忽略非本实例的ROI绘制结果，本实例SourceId: {LogSource}，消息SourceId: {result.SourceId}",
    LogSource);
                    return;
                }

                //如果成功，添加ROI到列表
                if (result.Success && result.RoiItem != null)
                {
                    // 自动生成名称
                    AssignRoiName(result.RoiItem);

                    // 添加到列表
                    RoiList.Add(result.RoiItem);
                    SelectedRoi = result.RoiItem;

                    LogService.Instance.Info($"ROI '{result.RoiItem.Name}' 添加成功，类型: {result.RoiItem.Roitype}", LogSource);

                    // 通知刷新显示
                    SendRefreshRoiDisplayMessage();
                }
                else if (!string.IsNullOrEmpty(result.ErrorMessage))
                {
                    LogService.Instance.Warn($"ROI绘制失败: {result.ErrorMessage}", LogSource);
                }
            }
            finally
            {
                // 重置绘制状态
                IsDrawingRoi = false;
                CurrentRoiType = RoiType.None;
                currentDrawRequestId = null;
            }
        }

        /// <summary>
        /// 为ROI分配唯一名称
        /// </summary>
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

            // 确保名称唯一
            string originalName = roi.Name;
            int suffix = 1;
            while (RoiList.Any(r => r.Name == roi.Name))
            {
                roi.Name = $"{originalName}_{suffix++}";
            }
        }

        /// <summary>
        /// 发送刷新ROI显示消息
        /// </summary>
        private void SendRefreshRoiDisplayMessage()
        {
            WeakReferenceMessenger.Default.Send(
                RefreshRoiDisplayMessage.Instance,
                Commons.TOKEN_REFRESH_ROI_DISPLAY);
        }

        #endregion

        #region ROI 绘制命令

        /// <summary>
        /// 绘制矩形ROI
        /// </summary>
        [RelayCommand]
        private void DrawRectangle()
        {
            SendDrawRoiRequest(RoiType.Rectangle);
        }

        /// <summary>
        /// 绘制旋转矩形ROI
        /// </summary>
        [RelayCommand]
        private void DrawRotatedRectangle()
        {
            SendDrawRoiRequest(RoiType.RotatedRectangle);
        }

        /// <summary>
        /// 绘制圆形ROI
        /// </summary>
        [RelayCommand]
        private void DrawCircle()
        {
            SendDrawRoiRequest(RoiType.Circle);
        }

        /// <summary>
        /// 绘制椭圆ROI
        /// </summary>
        [RelayCommand]
        private void DrawEllipse()
        {
            SendDrawRoiRequest(RoiType.Ellipse);
        }

        /// <summary>
        /// 绘制多边形ROI
        /// </summary>
        [RelayCommand]
        private void DrawPolygon()
        {
            SendDrawRoiRequest(RoiType.Polygon);
        }

        /// <summary>
        /// 绘制自由区域ROI
        /// </summary>
        [RelayCommand]
        private void DrawFreeRegion()
        {
            SendDrawRoiRequest(RoiType.FreeRegion);
        }

        /// <summary>
        /// 发送绘制ROI请求消息
        /// </summary>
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

            // 设置状态
            CurrentRoiType = roiType;
            IsDrawingRoi = true;

            // 创建请求
            var request = new RoiDrawRequest
            {
                RoiType = roiType,
                Color = color,
                SourceId = LogSource,
                RequestId = Guid.NewGuid()
            };

            currentDrawRequestId = request.RequestId;

            LogService.Instance.Info($"发送ROI绘制请求: {roiType}, RequestId: {request.RequestId}", LogSource);

            // 发送消息给ImageDisplayView
            WeakReferenceMessenger.Default.Send(
                new DrawRoiRequestMessage(request),  // 消息内容
                Commons.TOKEN_DRAW_ROI_REQUEST);  // 消息频道
        }

        /// <summary>
        /// 取消绘制ROI
        /// </summary>
        [RelayCommand]
        private void CancelDrawRoi()
        {
            if (!IsDrawingRoi) return;

            // 发送取消消息
            WeakReferenceMessenger.Default.Send<object, string>(
                true,
                Commons.TOKEN_CANCEL_ROI_DRAWING);

            IsDrawingRoi = false;
            CurrentRoiType = RoiType.None;
            currentDrawRequestId = null;

            LogService.Instance.Info("ROI绘制已取消", LogSource);
        }

        #endregion

        #region ROI 显示/隐藏命令

        /// <summary>
        /// 显示选中的ROI
        /// </summary>
        [RelayCommand]
        private void ShowSelectedRoi()
        {
            if (SelectedRoi == null)
            {
                MessageBox.Show("请先选择一个ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SelectedRoi.IsVisible = true;
            SendRefreshRoiDisplayMessage();
        }

        /// <summary>
        /// 显示所有ROI
        /// </summary>
        [RelayCommand]
        private void ShowAllRoi()
        {
            if (RoiList.Count == 0)
            {
                MessageBox.Show("没有可显示的ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            foreach (var roi in RoiList)
            {
                roi.IsVisible = true;
            }

            SendRefreshRoiDisplayMessage();
        }

        /// <summary>
        /// 隐藏选中的ROI
        /// </summary>
        [RelayCommand]
        private void HideSelectedRoi()
        {
            if (SelectedRoi == null)
            {
                MessageBox.Show("请先选择一个ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SelectedRoi.IsVisible = false;
            SendRefreshRoiDisplayMessage();
        }

        /// <summary>
        /// 隐藏所有ROI
        /// </summary>
        [RelayCommand]
        private void HideAllRoi()
        {
            if (RoiList.Count == 0)
            {
                MessageBox.Show("没有可隐藏的ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            foreach (var roi in RoiList)
            {
                roi.IsVisible = false;
            }

            SendRefreshRoiDisplayMessage();
        }

        /// <summary>
        /// 切换选中ROI的可见性
        /// </summary>
        [RelayCommand]
        private void ToggleSelectedRoiVisibility()
        {
            if (SelectedRoi == null)
            {
                MessageBox.Show("请先选择一个ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            SelectedRoi.IsVisible = !SelectedRoi.IsVisible;
            SendRefreshRoiDisplayMessage();
        }

        #endregion

        #region ROI 删除命令

        /// <summary>
        /// 删除选中的ROI
        /// </summary>
        [RelayCommand]
        private void DeleteSelectedRoi()
        {
            if (SelectedRoi == null)
            {
                MessageBox.Show("请先选择要删除的ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show($"确定要删除 '{SelectedRoi.Name}' 吗？", "确认删除",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                var roiToDelete = SelectedRoi;
                RoiList.Remove(roiToDelete);
                roiToDelete.Dispose();
                SelectedRoi = RoiList.Count > 0 ? RoiList[0] : null;

                SendRefreshRoiDisplayMessage();
            }
        }

        /// <summary>
        /// 删除所有ROI
        /// </summary>
        [RelayCommand]
        private void ClearAllRoi()
        {
            if (RoiList.Count == 0)
            {
                MessageBox.Show("没有可删除的ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var result = MessageBox.Show($"确定要删除所有 {RoiList.Count} 个ROI吗？", "确认删除",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                foreach (var roi in RoiList)
                {
                    roi.Dispose();
                }
                RoiList.Clear();
                SelectedRoi = null;
                roiNameCounter = 0;

                SendRefreshRoiDisplayMessage();
            }
        }

        /// <summary>
        /// 删除指定的ROI
        /// </summary>
        public void DeleteRoi(RoiItem roi)
        {
            if (roi == null || !RoiList.Contains(roi)) return;

            RoiList.Remove(roi);
            roi.Dispose();

            if (SelectedRoi == roi)
            {
                SelectedRoi = RoiList.Count > 0 ? RoiList[0] : null;
            }

            SendRefreshRoiDisplayMessage();
        }

        /// <summary>
        /// 根据名称删除ROI
        /// </summary>
        public bool DeleteRoiByName(string name)
        {
            var roi = RoiList.FirstOrDefault(r => r.Name == name);
            if (roi != null)
            {
                DeleteRoi(roi);
                return true;
            }
            return false;
        }

        #endregion

        #region ROI 其他操作命令

        /// <summary>
        /// 设置ROI颜色
        /// </summary>
        [RelayCommand]
        private void SetRoiColor(string? color)
        {
            if (SelectedRoi == null || string.IsNullOrEmpty(color)) return;

            SelectedRoi.Color = color;
            SendRefreshRoiDisplayMessage();
        }

        /// <summary>
        /// 复制选中的ROI
        /// </summary>
        [RelayCommand]
        private void DuplicateSelectedRoi()
        {
            if (SelectedRoi == null)
            {
                MessageBox.Show("请先选择要复制的ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var clonedRoi = SelectedRoi.Clone();
            AssignRoiName(clonedRoi);
            RoiList.Add(clonedRoi);
            SelectedRoi = clonedRoi;

            SendRefreshRoiDisplayMessage();
        }

        /// <summary>
        /// 移动ROI到顶层
        /// </summary>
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

        /// <summary>
        /// 移动ROI到底层
        /// </summary>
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

        #endregion

        #region ROI 管理方法

        /// <summary>
        /// 添加ROI（供外部调用）
        /// </summary>
        public void AddRoi(RoiItem roi)
        {
            if (roi == null) return;

            AssignRoiName(roi);
            RoiList.Add(roi);
            SelectedRoi = roi;
            IsDrawingRoi = false;
            CurrentRoiType = RoiType.None;

            SendRefreshRoiDisplayMessage();
        }

        /// <summary>
        /// 取消ROI绘制
        /// </summary>
        public void CancelRoiDrawing()
        {
            IsDrawingRoi = false;
            CurrentRoiType = RoiType.None;
            currentDrawRequestId = null;
        }

        /// <summary>
        /// 获取可见的ROI列表
        /// </summary>
        public IEnumerable<RoiItem> GetVisibleRois()
        {
            return RoiList.Where(r => r.IsVisible);
        }

        /// <summary>
        /// 根据名称查找ROI
        /// </summary>
        public RoiItem? FindRoiByName(string name)
        {
            return RoiList.FirstOrDefault(r => r.Name == name);
        }

        #endregion

        #region ROI 文件操作命令

        /// <summary>
        /// 保存ROI到文件
        /// </summary>
        [RelayCommand]
        private void SaveRoi()
        {
            if (RoiList.Count == 0)
            {
                MessageBox.Show("没有可保存的ROI", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "ROI文件|*.roi|所有文件|*.*",
                DefaultExt = ".roi",
                FileName = $"ROI_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    SaveRoiToFile(dialog.FileName);
                    MessageBox.Show($"成功保存 {RoiList.Count} 个ROI", "保存成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"保存ROI失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    LogService.Instance.Error($"保存ROI失败: {ex}", LogSource);
                }
            }
        }

        /// <summary>
        /// 从文件加载ROI
        /// </summary>
        [RelayCommand]
        private void LoadRoi()
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "ROI文件|*.roi|所有文件|*.*"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    int loadedCount = LoadRoiFromFile(dialog.FileName);
                    MessageBox.Show($"成功加载 {loadedCount} 个ROI", "加载成功", MessageBoxButton.OK, MessageBoxImage.Information);
                    SendRefreshRoiDisplayMessage();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载ROI失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    LogService.Instance.Error($"加载ROI失败: {ex}", LogSource);
                }
            }
        }

        /// <summary>
        /// 保存ROI到文件
        /// </summary>
        private void SaveRoiToFile(string filePath)
        {
            string? baseDir = Path.GetDirectoryName(filePath);

            using var writer = new StreamWriter(filePath);
            writer.WriteLine($"# ROI File - Created: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            writer.WriteLine($"ROI_COUNT:{RoiList.Count}");
            writer.WriteLine();

            foreach (var roi in RoiList)
            {
                writer.WriteLine($"[ROI]");
                writer.WriteLine($"TYPE:{roi.Roitype}");
                writer.WriteLine($"NAME:{roi.Name}");
                writer.WriteLine($"COLOR:{roi.Color}");
                writer.WriteLine($"VISIBLE:{roi.IsVisible}");
                writer.WriteLine($"LINEWIDTH:{roi.LineWidth}");
                writer.WriteLine($"DESCRIPTION:{roi.Description}");

                switch (roi.Roitype)
                {
                    case RoiType.Rectangle:
                        writer.WriteLine($"X:{roi.X:F6}");
                        writer.WriteLine($"Y:{roi.Y:F6}");
                        writer.WriteLine($"Width:{roi.Width:F6}");
                        writer.WriteLine($"Height:{roi.Height:F6}");
                        break;

                    case RoiType.RotatedRectangle:
                        writer.WriteLine($"ROW:{roi.Row:F6}");
                        writer.WriteLine($"COL:{roi.Col:F6}");
                        writer.WriteLine($"PHI:{roi.Phi:F6}");
                        writer.WriteLine($"LENGTH1:{roi.Length1:F6}");
                        writer.WriteLine($"LENGTH2:{roi.Length2:F6}");
                        break;

                    case RoiType.Circle:
                        writer.WriteLine($"ROW:{roi.Row:F6}");
                        writer.WriteLine($"COL:{roi.Col:F6}");
                        writer.WriteLine($"RADIUS:{roi.Radius:F6}");
                        break;

                    case RoiType.Ellipse:
                        writer.WriteLine($"ROW:{roi.Row:F6}");
                        writer.WriteLine($"COL:{roi.Col:F6}");
                        writer.WriteLine($"PHI:{roi.Phi:F6}");
                        writer.WriteLine($"RADIUS1:{roi.Radius1:F6}");
                        writer.WriteLine($"RADIUS2:{roi.Radius2:F6}");
                        break;

                    case RoiType.Polygon:
                        if (roi.Rows != null && roi.Cols != null)
                        {
                            writer.WriteLine($"ROWS:{string.Join(",", roi.Rows.Select(r => r.ToString("F6")))}");
                            writer.WriteLine($"COLS:{string.Join(",", roi.Cols.Select(c => c.ToString("F6")))}");
                        }
                        break;

                    case RoiType.FreeRegion:
                        if (roi.Region != null && !string.IsNullOrEmpty(baseDir))
                        {
                            string regionFileName = $"{Path.GetFileNameWithoutExtension(filePath)}_region_{roi.Name}.hobj";
                            string regionFilePath = Path.Combine(baseDir, regionFileName);
                            HOperatorSet.WriteRegion(roi.Region, regionFilePath);
                            writer.WriteLine($"REGION_FILE:{regionFileName}");
                        }
                        break;
                }

                writer.WriteLine($"[/ROI]");
                writer.WriteLine();
            }
        }

        /// <summary>
        /// 从文件加载ROI
        /// </summary>
        private int LoadRoiFromFile(string filePath)
        {
            // 询问是否清除现有ROI
            if (RoiList.Count > 0)
            {
                var result = MessageBox.Show("是否清除现有的ROI后再加载？\n\n是 - 清除后加载\n否 - 追加到现有列表",
                    "加载选项", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);

                if (result == MessageBoxResult.Cancel) return 0;

                if (result == MessageBoxResult.Yes)
                {
                    foreach (var roi in RoiList)
                    {
                        roi.Dispose();
                    }
                    RoiList.Clear();
                    roiNameCounter = 0;
                }
            }

            int loadedCount = 0;
            string? baseDir = Path.GetDirectoryName(filePath);

            using var reader = new StreamReader(filePath);
            string? line;
            RoiItem? currentRoi = null;
            bool inRoiBlock = false;

            while ((line = reader.ReadLine()) != null)
            {
                line = line.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;

                if (line == "[ROI]")
                {
                    currentRoi = new RoiItem();
                    inRoiBlock = true;
                    continue;
                }

                if (line == "[/ROI]" && currentRoi != null)
                {
                    bool success = false;

                    if (currentRoi.Roitype == RoiType.FreeRegion)
                    {
                        success = currentRoi.Region != null;
                    }
                    else
                    {
                        success = currentRoi.RebuildRegion();
                    }

                    if (success)
                    {
                        // 确保名称唯一
                        string baseName = currentRoi.Name;
                        int suffix = 1;
                        while (RoiList.Any(r => r.Name == currentRoi.Name))
                        {
                            currentRoi.Name = $"{baseName}_{suffix++}";
                        }

                        RoiList.Add(currentRoi);
                        loadedCount++;
                    }
                    else
                    {
                        currentRoi.Dispose();
                    }

                    currentRoi = null;
                    inRoiBlock = false;
                    continue;
                }

                if (!inRoiBlock || currentRoi == null) continue;

                // 解析属性
                int colonIndex = line.IndexOf(':');
                if (colonIndex <= 0) continue;

                string key = line.Substring(0, colonIndex).Trim();
                string value = line.Substring(colonIndex + 1).Trim();

                try
                {
                    switch (key)
                    {
                        case "TYPE":
                            currentRoi.Roitype = Enum.Parse<RoiType>(value);
                            break;
                        case "NAME":
                            currentRoi.Name = value;
                            break;
                        case "COLOR":
                            currentRoi.Color = value;
                            break;
                        case "VISIBLE":
                            currentRoi.IsVisible = bool.Parse(value);
                            break;
                        case "LINEWIDTH":
                            currentRoi.LineWidth = int.Parse(value);
                            break;
                        case "DESCRIPTION":
                            currentRoi.Description = value;
                            break;
                        case "ROW1":
                            currentRoi.X = int.Parse(value);
                            break;
                        case "COL1":
                            currentRoi.Y = int.Parse(value);
                            break;
                        case "ROW2":
                            currentRoi.Width = int.Parse(value);
                            break;
                        case "COL2":
                            currentRoi.Height = int.Parse(value);
                            break;
                        case "ROW":
                            currentRoi.Row = double.Parse(value);
                            break;
                        case "COL":
                            currentRoi.Col = double.Parse(value);
                            break;
                        case "PHI":
                            currentRoi.Phi = double.Parse(value);
                            break;
                        case "LENGTH1":
                            currentRoi.Length1 = double.Parse(value);
                            break;
                        case "LENGTH2":
                            currentRoi.Length2 = double.Parse(value);
                            break;
                        case "RADIUS":
                            currentRoi.Radius = double.Parse(value);
                            break;
                        case "RADIUS1":
                            currentRoi.Radius1 = double.Parse(value);
                            break;
                        case "RADIUS2":
                            currentRoi.Radius2 = double.Parse(value);
                            break;
                        case "ROWS":
                            currentRoi.Rows = value.Split(',').Select(double.Parse).ToArray();
                            break;
                        case "COLS":
                            currentRoi.Cols = value.Split(',').Select(double.Parse).ToArray();
                            break;
                        case "REGION_FILE":
                            if (!string.IsNullOrEmpty(baseDir))
                            {
                                string regionPath = Path.Combine(baseDir, value);
                                if (File.Exists(regionPath))
                                {
                                    HOperatorSet.ReadRegion(out HObject region, regionPath);
                                    currentRoi.Region = region;
                                }
                            }
                            break;
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Warn($"解析ROI属性失败: {key}={value}, 错误: {ex.Message}", LogSource);
                }
            }

            return loadedCount;
        }

        #endregion

        #region 模板操作命令

        /// <summary>
        /// 保存模板
        /// </summary>
        [RelayCommand]
        private void SaveTemplate()
        {
            if (CurrentFrameData == null)
            {
                MessageBox.Show("请先获取图像", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (RoiList.Count == 0)
            {
                MessageBox.Show("请先绘制ROI区域", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Shape Model|*.shm|所有文件|*.*",
                DefaultExt = ".shm",
                FileName = $"Template_{RoiList.Count}RoiList_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    List<RoiItem> roiItems = RoiList.ToList();
                    SaveTemplateToFile(dialog.FileName, roiItems);
                    TemplateSavePath = dialog.FileName;
                    MessageBox.Show("模板保存成功", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"保存模板失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    LogService.Instance.Error($"保存模板失败: {ex}", LogSource);
                }
            }
        }

        /// <summary>
        /// 保存模板到文件（一次性合并所有ROI区域，无需循环）
        /// </summary>
        private void SaveTemplateToFile(string filePath, List<RoiItem> roiList)
        {
            if (CurrentFrameData == null || roiList == null || roiList.Count == 0)
            {
                LogService.Instance.Warn("保存模板失败：图像为空或ROI列表为空", LogSource);
                return;
            }

            var validRoiRegions = roiList
                .Where(roi => roi.IsVisible && roi.Region != null)
                .Select(roi => new { Roi = roi, Region = roi.Region })
                .Where(x =>
                {
                    HOperatorSet.CountObj(x.Region, out HTuple objCount);
                    return objCount > 0;
                })
                .Select(x => x.Region)
                .ToList();

            if (validRoiRegions.Count == 0)
            {
                throw new Exception("无有效可见的ROI区域，无法合并创建模板");
            }

            lock (imageLock)
            {
                HObject mergedRegion = null;
                HObject reducedImage = null;

                try
                {
                    HOperatorSet.GenEmptyRegion(out mergedRegion);
                    foreach (var region in validRoiRegions)
                    {
                        HOperatorSet.Union2(mergedRegion, region, out HObject unionResult);
                        mergedRegion?.Dispose();
                        mergedRegion = unionResult;
                    }

                    HOperatorSet.CountObj(mergedRegion, out HTuple mergedObjCount);
                    if (mergedObjCount == 0)
                    {
                        throw new Exception("ROI区域合并后为空，无法创建模板");
                    }

                    HOperatorSet.ReduceDomain(CurrentFrameData.ToHObject(), mergedRegion, out reducedImage);

                    HOperatorSet.CreateShapeModel(reducedImage, "auto",
                        -0.39, 0.79, "auto", "auto", "use_polarity",
                        "auto", "auto", out HTuple modelId);

                    HOperatorSet.WriteShapeModel(modelId, filePath);
                    LogService.Instance.Info($"模板保存成功，一次性合并 {validRoiRegions.Count} 个ROI区域", LogSource);

                    HOperatorSet.ClearShapeModel(modelId);
                }
                finally
                {
                    mergedRegion?.Dispose();
                    reducedImage?.Dispose();
                }
            }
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

        /// <summary>
        /// 更新状态信息
        /// </summary>
        public void UpdateStatusText()
        {
            if (SelectedCamera == null)
            {
                CurrentCameraIsConnected = false;

                StatusText = "未选择相机";
            }
            else if (SelectedCamera.IsGrabbing)
            {
                StatusText = "采集中";
            }
            else if (SelectedCamera.IsConnected)
            {
                CurrentCameraIsConnected = true;
                StatusText = "已连接";
            }
            else
            {
                CurrentCameraIsConnected = false;
                StatusText = "未连接";
            }
        }

        /// <summary>
        /// 保存图像
        /// </summary>
        [RelayCommand]
        private void SaveImage()
        {
            if (CurrentFrameData == null) return;

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "BMP图像|*.bmp|PNG图像|*.png|JPEG图像|*.jpg|TIFF图像|*.tiff|所有文件|*.*",
                DefaultExt = ".bmp",
                FileName = $"Image_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (dialog.ShowDialog() == true)
            {
                lock (imageLock)
                {
                    try
                    {
                        string ext = System.IO.Path.GetExtension(dialog.FileName).ToLower();
                        string format = ext switch
                        {
                            ".png" => "png",
                            ".jpg" or ".jpeg" => "jpeg",
                            ".tiff" or ".tif" => "tiff",
                            _ => "bmp"
                        };

                        HOperatorSet.WriteImage(CurrentFrameData.ToHObject(), format, 0, dialog.FileName);
                        LogService.Instance.Info($"图像已保存到: {dialog.FileName}", LogSource);
                    }
                    catch (Exception ex)
                    {
                        LogService.Instance.Error($"保存图像失败: {ex.Message}", LogSource);
                        return;
                    }
                }
            }
        }

        /// <summary>
        /// 加载图像
        /// </summary>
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

                    lock (imageLock)
                    {
                        CurrentFrameData = FrameData.FromHObject(image);
                    }

                    HOperatorSet.GetImageSize(image, out HTuple width, out HTuple height);
                    if (SelectedCamera != null)
                    {
                        SelectedCamera.Config.Width = width.I;
                        SelectedCamera.Config.Height = height.I;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"加载图像失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        /// <summary>
        /// 自适应窗口
        /// </summary>
        [RelayCommand]
        private void FitWindow()
        {
            WeakReferenceMessenger.Default.Send<string, string>("FitWindow", Commons.TOKEN_IMAGE_FIT_WINDOW);
        }

        [RelayCommand]
        private void Zoom1To1()
        {
            WeakReferenceMessenger.Default.Send<string, string>("Zoom1To1", Commons.TOKEN_IMAGE_ZOOM_1TO1);
        }

        #endregion

        #region 相机选择变更命令

        /// <summary>
        /// 相机选择变更命令
        /// </summary>
        [RelayCommand]
        private void OnCameraSelectionChanged(RoutedPropertyChangedEventArgs<ICamera>? args)
        {
            UpdateStatusText();
            SetGrabState();
            if (args?.NewValue != null)
            {
                LogService.Instance.Info($"相机切换到: {args.NewValue.Config.Name}", LogSource);
            }
        }

        /// <summary>
        /// 连接状态变更命令
        /// </summary>
        [RelayCommand]
        private void OnConnectionStateChanged(RoutedPropertyChangedEventArgs<bool> e)
        {
            UpdateStatusText();
            SetGrabState();
        }

        #endregion

        #region 相机控制命令

        /// <summary>
        /// 刷新相机列表
        /// </summary>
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
        /// 连接相机
        /// </summary>
        [RelayCommand]
        private async Task ConnectAsync()
        {
            if (SelectedCamera == null || IsBusy) return;

            try
            {
                IsBusy = true;
                bool result = await Task.Run(() => SelectedCamera.Connect());

                if (!result)
                {
                    MessageBox.Show("相机连接失败", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                UpdateStatusText();
                SetGrabState();
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 断开连接
        /// </summary>
        [RelayCommand]
        private async Task DisconnectAsync()
        {
            if (SelectedCamera == null || IsBusy) return;

            try
            {
                IsBusy = true;
                bool result = await Task.Run(() => SelectedCamera.Disconnect());

                if (result)
                {
                    LogService.Instance.Info($"{SelectedCamera.Config.Name} 关闭成功", LogSource);
                }

                UpdateStatusText();
                SetGrabState();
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
                UpdateStatusText();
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

        /// <summary>
        /// 软触发
        /// </summary>
        [RelayCommand]
        private void SoftTrigger()
        {
            if (SelectedCamera == null || !SelectedCamera.IsGrabbing) return;
            SelectedCamera.TriggerOnce();
        }

        #endregion

        #region 参数设置命令

        /// <summary>
        /// 应用曝光
        /// </summary>
        [RelayCommand]
        private void ApplyExposure()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    if (!bopixelCamera.SetExposureTime(SelectedCamera.Config.ExposureTime))
                    {
                        MessageBox.Show("设置曝光时间失败", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                        LogService.Instance.Error($"设置曝光时间失败: {SelectedCamera.Config.ExposureTime}", LogSource);
                    }
                    break;
            }
        }

        /// <summary>
        /// 应用增益
        /// </summary>
        [RelayCommand]
        private void ApplyGain()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    if (!bopixelCamera.SetGain(SelectedCamera.Config.Gain))
                    {
                        MessageBox.Show("设置增益失败", "错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                        LogService.Instance.Error($"设置增益失败: {SelectedCamera.Config.Gain}", LogSource);
                    }
                    break;
            }
        }

        /// <summary>
        /// 自由运行模式
        /// </summary>
        [RelayCommand]
        private void ConfigureFreeRun()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    if (bopixelCamera.ConfigureFreeRunMode())
                    {
                        SelectedCamera.Config.TriggerMode = TriggerMode.Off;
                    }
                    break;
            }
        }

        /// <summary>
        /// 软触发模式
        /// </summary>
        [RelayCommand]
        private void ConfigureSoftwareTrigger()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    if (bopixelCamera.ConfigureSoftwareTriggerMode(
                        SelectedCamera.Config.DeviceFramePeriod,
                        SelectedCamera.Config.DeviceExposureTime,
                        SelectedCamera.Config.DevicePulseNumber))
                    {
                        SelectedCamera.Config.TriggerMode = TriggerMode.On;
                        SelectedCamera.Config.TriggerSource = TriggerSource.Software;
                    }
                    break;
            }
        }

        /// <summary>
        /// 硬触发模式
        /// </summary>
        [RelayCommand]
        private void SetCameraHardTrigger()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected) return;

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
        }

        /// <summary>
        /// 读取参数
        /// </summary>
        [RelayCommand]
        private void ReadParameters()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    SelectedCamera.Config.ExposureTime = bopixelCamera.GetExposureTime();
                    SelectedCamera.Config.Gain = bopixelCamera.GetGain();
                    var roi = bopixelCamera.GetRoi();
                    SelectedCamera.Config.Width = roi.Width;
                    SelectedCamera.Config.Height = roi.Height;
                    break;
            }
        }

        /// <summary>
        /// 保存参数
        /// </summary>
        [RelayCommand]
        private void SaveParameters()
        {
            if (SelectedCamera == null || !SelectedCamera.IsConnected) return;

            switch (SelectedCamera)
            {
                case BopixelCamera bopixelCamera:
                    CameraService?.SaveCameraConfig(SelectedCamera.Config);
                    break;
            }
        }

        #endregion

        #region 相机事件处理
        private void FrameArrived(object? sender, FrameData e)
        {
            CurrentFrameData = e;
        }
        private void OnCameraAdded(object? sender, ICamera camera)
        {
            dispatcher.BeginInvoke(() =>
            {
                if (!Cameras.Contains(camera))
                    Cameras.Add(camera);
            });
        }

        private void OnCameraRemoved(object? sender, string cameraName)
        {
            dispatcher.BeginInvoke(() =>
            {
                var camera = Cameras.FirstOrDefault(c => c.Config.Name == cameraName);
                if (camera != null)
                {
                    Cameras.Remove(camera);
                    if (SelectedCamera == camera)
                        SelectedCamera = Cameras.Count > 0 ? Cameras[0] : null;
                }
            });
        }

        private void OnGlobalFrameArrived(object? sender, FrameGrabbedEventArgs e)
        {
            if (SelectedCamera == null || e.CameraName != SelectedCamera.Config.Name) return;
            if (isProcessingFrame) return;

            try
            {
                isProcessingFrame = true;
                // 处理帧逻辑
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"处理帧异常: {ex.Message}", LogSource);
            }
            finally
            {
                isProcessingFrame = false;
            }
        }

        private void OnGlobalErrorOccurred(object? sender, CameraErrorEvents e)
        {
            dispatcher.BeginInvoke(() =>
            {
                StatusText = $"错误: {e.ErrorMessage}";
            });
        }

        #endregion

        #region Dispose

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposed) return;

            if (disposing)
            {
                // 取消消息订阅
                WeakReferenceMessenger.Default.UnregisterAll(this);

                if (CameraService != null)
                {
                    CameraService.CameraAdded -= OnCameraAdded;
                    CameraService.CameraRemoved -= OnCameraRemoved;
                    CameraService.GlobalFrameArrived -= OnGlobalFrameArrived;
                    CameraService.GlobalErrorOccurred -= OnGlobalErrorOccurred;
                }

                foreach (var roi in RoiList)
                    roi.Dispose();
                RoiList.Clear();
            }

            disposed = true;
        }

        ~CameraViewModel()
        {
            Dispose(false);
        }

        #endregion
    }
}