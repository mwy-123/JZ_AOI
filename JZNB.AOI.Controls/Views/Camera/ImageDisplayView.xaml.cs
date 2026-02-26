using CommunityToolkit.Mvvm.Input;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.Camera.ROI;
using JZNB.AOI.Model.UIInteraction;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace JZNB.AOI.Controls.Views.Camera
{
    /// <summary>
    /// 图像显示模块 - 第一部分：基础结构与ROI绘制
    /// </summary>
    public partial class ImageDisplayView : UserControl, IImageDisplayInterface
    {
        #region 私有字段

        /// <summary>
        /// Halcon窗口是否已初始化
        /// </summary>
        private bool _isHwindowInit;

        /// <summary>
        /// 当前显示的图像引用
        /// </summary>
        private HImage? _currentDisplayImage;

        /// <summary>
        /// 显示锁对象
        /// </summary>
        private readonly object _displayLock = new();

        /// <summary>
        /// 图像宽度（像素）
        /// </summary>
        private double _imageWidth;

        /// <summary>
        /// 图像高度（像素）
        /// </summary>
        private double _imageHeight;

        #endregion

        #region 日志标识

        public string LogSource => "ImageDisplayView";

        #endregion

        #region 公共属性

        /// <summary>
        /// 当前缩放比例
        /// </summary>
        public double CurrentZoom
        {
            get
            {
                if (CurrentHWinow == null || _imageWidth <= 0) return 1.0;
                try
                {
                    CurrentHWinow.GetPart(out HTuple row1, out HTuple col1, out HTuple row2, out HTuple col2);
                    double visibleWidth = col2.D - col1.D;
                    if (visibleWidth <= 0) return 1.0;
                    return _imageWidth / visibleWidth;
                }
                catch
                {
                    return 1.0;
                }
            }
        }

        /// <summary>
        /// 窗口是否已初始化
        /// </summary>
        public bool IsHwindowInit => _isHwindowInit;

        /// <summary>
        /// 获取当前显示的图像
        /// </summary>
        public HObject? CurrentImage
        {
            get
            {
                lock (_displayLock)
                {
                    return _currentDisplayImage;
                }
            }
        }

        /// <summary>
        /// 绘制ROI模式--点击绘制
        /// </summary>
        public bool IsRoiDarwing { get; set; } = false;

        /// <summary>
        /// 绘制ROI颜色,目前只在点击绘制模式生效
        /// </summary>
        public string color { get; set; } = "red";
        #endregion

        #region 依赖属性 - 状态

        public static readonly DependencyProperty IsConnectedProperty =
            DependencyProperty.Register(nameof(IsConnected), typeof(bool), typeof(ImageDisplayView),
                new PropertyMetadata(false));

        public bool IsConnected
        {
            get => (bool)GetValue(IsConnectedProperty);
            set => SetValue(IsConnectedProperty, value);
        }

        public static readonly DependencyProperty IsGrabbingProperty =
            DependencyProperty.Register(nameof(IsGrabbing), typeof(bool), typeof(ImageDisplayView),
                new PropertyMetadata(false));

        public bool IsGrabbing
        {
            get => (bool)GetValue(IsGrabbingProperty);
            set => SetValue(IsGrabbingProperty, value);
        }

        public static readonly DependencyProperty IsBusyProperty =
            DependencyProperty.Register(nameof(IsBusy), typeof(bool), typeof(ImageDisplayView),
                new PropertyMetadata(false));

        public bool IsBusy
        {
            get => (bool)GetValue(IsBusyProperty);
            set => SetValue(IsBusyProperty, value);
        }

        public static readonly DependencyProperty StatusTextProperty =
            DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(ImageDisplayView),
                new PropertyMetadata("未连接"));

        /// <summary>
        /// 状态文本信息
        /// </summary>
        public string StatusText
        {
            get => (string)GetValue(StatusTextProperty);
            set => SetValue(StatusTextProperty, value);
        }

        public static readonly DependencyProperty IsCalibratingProperty =
            DependencyProperty.Register(nameof(IsCalibrating), typeof(bool), typeof(ImageDisplayView),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>
        /// 是否正在标定
        /// </summary>
        public bool IsCalibrating
        {
            get => (bool)GetValue(IsCalibratingProperty);
            set => SetValue(IsCalibratingProperty, value);
        }

        #endregion

        #region IImageDisplayService 图层访问

        /// <summary>
        /// 图像图层
        /// </summary>
        public ImageLayer ImageLayer => GetLayer<ImageLayer>();

        /// <summary>
        /// 轮廓图层
        /// </summary>
        public ContourLayer ContourLayer => GetLayer<ContourLayer>();

        /// <summary>
        /// ROI图层
        /// </summary>
        public ROILayer ROILayer => GetLayer<ROILayer>();

        /// <summary>
        /// 辅助线图层
        /// </summary>
        public GuideLayer GuideLayer => GetLayer<GuideLayer>();

        /// <summary>
        /// 标注图层
        /// </summary>
        public AnnotationLayer AnnotationLayer => GetLayer<AnnotationLayer>();

        /// <summary>
        /// 获取图层（泛型）
        /// </summary>
        public T? GetLayer<T>() where T : DisplayLayer
        {
            var layerType = typeof(T) switch
            {
                Type t when t == typeof(ImageLayer) => DisplayLayerType.Image,
                Type t when t == typeof(ContourLayer) => DisplayLayerType.Contours,
                Type t when t == typeof(ROILayer) => DisplayLayerType.Rois,
                Type t when t == typeof(GuideLayer) => DisplayLayerType.Guides,
                Type t when t == typeof(AnnotationLayer) => DisplayLayerType.Annotations,
                _ => DisplayLayerType.Image
            };

            return GetLayer(layerType) as T;
        }


        /// <summary>
        /// 显示服务接口 - 用于 ViewModel 访问控件方法
        /// </summary>
        public static readonly DependencyProperty DisplayServiceProperty =
            DependencyProperty.Register(
                nameof(DisplayService),
                typeof(IImageDisplayInterface),
                typeof(ImageDisplayView),
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>
        /// 显示服务接口
        /// </summary>
        public IImageDisplayInterface? DisplayService
        {
            get => (IImageDisplayInterface?)GetValue(DisplayServiceProperty);
            set => SetValue(DisplayServiceProperty, value);
        }
        #endregion

        #region 依赖属性 - 图像信息

        /// <summary>
        /// 图片数据
        /// </summary>
        public static readonly DependencyProperty FrameDataProperty =
            DependencyProperty.Register(
                nameof(FrameData),
                typeof(FrameData),
                typeof(ImageDisplayView),
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnFrameDataChanged));

        /// <summary>
        /// 图片数据
        /// </summary>
        public FrameData FrameData
        {
            get { return (FrameData)GetValue(FrameDataProperty); }
            set { SetValue(FrameDataProperty, value); }
        }

        /// <summary>
        /// FrameData 属性变化回调
        /// </summary>
        private static void OnFrameDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ImageDisplayView view)
            {
                view.HandleFrameDataChangedAsync(e.OldValue as FrameData, e.NewValue as FrameData);
            }
        }


        /// <summary>
        /// 处理 FrameData 变化
        /// </summary>
        private async void HandleFrameDataChangedAsync(FrameData? oldFrame, FrameData? newFrame)
        {
            if (newFrame == null || !newFrame.IsValid || !_isHwindowInit)
                return;

            HImage? hImage = null;
            HTuple width = new HTuple(), height = new HTuple();
            try
            {
                hImage = await Task.Run(() =>
                {
                    try
                    {
                        HImage image = newFrame.ToHImage();
                        if (image != null)
                        {
                            HOperatorSet.GetImageSize(image, out width, out height);
                            _imageWidth = width.D;
                            _imageHeight = height.D;
                        }
                        return image;
                    }
                    catch (Exception ex)
                    {
                        LogService.Instance.Error($"转换图像失败: {ex.Message}", LogSource);
                        return null;
                    }
                });

                if (hImage == null)return;

                if (_currentDisplayImage == null)
                {
                    ImageToWindow();
                }

                var layer = GetLayer(DisplayLayerType.Image);
                if (layer is ImageLayer imageLayer)
                {
                    imageLayer.SetImage(hImage);
                    FrameCount = newFrame.FrameId;
                    RequestRender();
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"异步显示图像失败: {ex.Message}", LogSource);
            }
            finally
            {
                hImage?.Dispose();
                width?.Dispose();
                height?.Dispose();
            }
        }



        public static readonly DependencyProperty FrameCountProperty =
            DependencyProperty.Register(nameof(FrameCount), typeof(ulong), typeof(ImageDisplayView),
                new PropertyMetadata(0UL));

        public ulong FrameCount
        {
            get => (ulong)GetValue(FrameCountProperty);
            set => SetValue(FrameCountProperty, value);
        }



        /// <summary>
        /// 图层管理
        /// </summary>
        public Dictionary<DisplayLayerType, DisplayLayer> Layers
        {
            get { return (Dictionary<DisplayLayerType, DisplayLayer>)GetValue(LayersProperty); }
            set { SetValue(LayersProperty, value); }
        }

        public static readonly DependencyProperty LayersProperty =
            DependencyProperty.Register(
                nameof(Layers),
                typeof(Dictionary<DisplayLayerType, DisplayLayer>),
                typeof(ImageDisplayView),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));



        /// <summary>
        /// ROI管理图层
        /// </summary>
        public ROILayer ROILayers
        {
            get { return (ROILayer)GetValue(ROILayersProperty); }
            set { SetValue(ROILayersProperty, value); }
        }

        public static readonly DependencyProperty ROILayersProperty =
            DependencyProperty.Register(
                nameof(ROILayers),
                typeof(ROILayer),
                typeof(ImageDisplayView),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));




        /// <summary>
        /// 窗口句柄
        /// </summary>
        public HWindow CurrentHWinow
        {
            get { return (HWindow)GetValue(CurrentHWinowProperty); }
            set { SetValue(CurrentHWinowProperty, value); }
        }

        public static readonly DependencyProperty CurrentHWinowProperty =
            DependencyProperty.Register(nameof(CurrentHWinow), typeof(HWindow), typeof(ImageDisplayView), new FrameworkPropertyMetadata(null,FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
        #endregion

        #region 依赖属性 - 显示文本

        public static readonly DependencyProperty ZoomInfoTextProperty =
            DependencyProperty.Register(nameof(ZoomInfoText), typeof(string), typeof(ImageDisplayView),
                new PropertyMetadata("100%"));

        public string ZoomInfoText
        {
            get => (string)GetValue(ZoomInfoTextProperty);
            set => SetValue(ZoomInfoTextProperty, value);
        }

        public static readonly DependencyProperty MouseInfoTextProperty =
            DependencyProperty.Register(nameof(MouseInfoText), typeof(string), typeof(ImageDisplayView),
                new PropertyMetadata("X: 0  Y: 0  Gray: 0"));

        public string MouseInfoText
        {
            get => (string)GetValue(MouseInfoTextProperty);
            set => SetValue(MouseInfoTextProperty, value);
        }

        public static readonly DependencyProperty DrawingHintTextProperty =
            DependencyProperty.Register(nameof(DrawingHintText), typeof(string), typeof(ImageDisplayView),
                new PropertyMetadata("正在绘制ROI，右键完成/ESC取消"));

        public string DrawingHintText
        {
            get => (string)GetValue(DrawingHintTextProperty);
            set => SetValue(DrawingHintTextProperty, value);
        }

        #endregion

        #region 依赖属性 - 显示控制

        public static readonly DependencyProperty ShowStatusBarProperty =
            DependencyProperty.Register(nameof(ShowStatusBar), typeof(bool), typeof(ImageDisplayView),
                new PropertyMetadata(true));

        public bool ShowStatusBar
        {
            get => (bool)GetValue(ShowStatusBarProperty);
            set => SetValue(ShowStatusBarProperty, value);
        }

        public static readonly DependencyProperty ShowZoomInfoProperty =
            DependencyProperty.Register(nameof(ShowZoomInfo), typeof(bool), typeof(ImageDisplayView),
                new PropertyMetadata(true));

        public bool ShowZoomInfo
        {
            get => (bool)GetValue(ShowZoomInfoProperty);
            set => SetValue(ShowZoomInfoProperty, value);
        }

        public static readonly DependencyProperty ShowMouseInfoProperty =
            DependencyProperty.Register(nameof(ShowMouseInfo), typeof(bool), typeof(ImageDisplayView),
                new PropertyMetadata(true));

        public bool ShowMouseInfo
        {
            get => (bool)GetValue(ShowMouseInfoProperty);
            set => SetValue(ShowMouseInfoProperty, value);
        }

        public static readonly DependencyProperty ShowImageSizeProperty =
            DependencyProperty.Register(nameof(ShowImageSize), typeof(bool), typeof(ImageDisplayView),
                new PropertyMetadata(true));

        public bool ShowImageSize
        {
            get => (bool)GetValue(ShowImageSizeProperty);
            set => SetValue(ShowImageSizeProperty, value);
        }

        public static readonly DependencyProperty ShowFrameCountProperty =
            DependencyProperty.Register(nameof(ShowFrameCount), typeof(bool), typeof(ImageDisplayView),
                new PropertyMetadata(true));

        public bool ShowFrameCount
        {
            get => (bool)GetValue(ShowFrameCountProperty);
            set => SetValue(ShowFrameCountProperty, value);
        }

        public static readonly DependencyProperty ShowFrameRateProperty =
            DependencyProperty.Register(nameof(ShowFrameRate), typeof(bool), typeof(ImageDisplayView),
                new PropertyMetadata(true));

        public bool ShowFrameRate
        {
            get => (bool)GetValue(ShowFrameRateProperty);
            set => SetValue(ShowFrameRateProperty, value);
        }

        #endregion

        #region 构造函数

        public ImageDisplayView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            Unloaded += OnUnloaded;
            SizeChanged += OnSizeChanged;
        }

        #endregion

        #region 生命周期

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (HalconWindow?.HalconWindow == null)
            {
                LogService.Instance.Debug("HalconWindow 控件为空", LogSource);
                return;
            }

            InitializeLayers();
            InitializeHalconWindow();
            var roilayer = GetLayer(DisplayLayerType.Rois);
            if (roilayer is ROILayer rOILayer)
            {
                rOILayer._hWindow = CurrentHWinow;
            }

            DisplayService = this;

           
            LogService.Instance.Debug("ImageDisplayView 已加载", LogSource);
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
           
            // 取消订阅
            if (Layers != null)
            {
                foreach (var layer in Layers.Values)
                {
                    layer.LayerContentChanged -= OnLayerContentChanged;
                }
            }
            Cleanup();
            // 清除服务引用
            DisplayService = null;
            LogService.Instance.Debug("ImageDisplayView 已卸载", LogSource);
        }
        #endregion

        #region Halcon窗口初始化

        private void InitializeHalconWindow()
        {
            if (_isHwindowInit) return;

            try
            {

                // 挂接鼠标事件
                HalconWindow.HMouseMove += OnHMouseMove;
                HalconWindow.HMouseWheel += OnHMouseWheel;
                HalconWindow.HMouseDown += OnHMouseClick;

                CurrentHWinow = HalconWindow.HalconWindow;

                CurrentHWinow.SetLineWidth(1);
                CurrentHWinow.SetDraw("margin");
                CurrentHWinow.ClearWindow();

                _isHwindowInit = true;

                LogService.Instance.Debug("Halcon窗口初始化成功", LogSource);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"初始化Halcon窗口失败: {ex.Message}", LogSource);
            }
        }

        private void Cleanup()
        {
            lock (_displayLock)
            {
                _currentDisplayImage?.Dispose();
                _currentDisplayImage = null;
            }

            if (GetLayer(DisplayLayerType.Rois) is ROILayer rOILayer)
            {
                rOILayer.ClearROIs();
            }

            if (HalconWindow != null && _isHwindowInit)
            {
                try
                {
                    HalconWindow.HMouseMove -= OnHMouseMove;
                    HalconWindow.HMouseWheel -= OnHMouseWheel;
                    HalconWindow.HMouseDown -= OnHMouseClick;
                }
                catch { }
            }
            _isHwindowInit = false;
        }

        #endregion

        #region 绘制时间声明

        public event EventHandler<RoiCreatedEventArgs>? RoiCreated;

        public class RoiCreatedEventArgs : EventArgs
        {
            public RoiItem CreatedRoi { get; }
            public double ClickRow { get; }
            public double ClickColumn { get; }

            public RoiCreatedEventArgs(RoiItem roi, double row, double col)
            {
                CreatedRoi = roi;
                ClickRow = row;
                ClickColumn = col;
            }
        }


        #endregion

        #region 鼠标事件处理

        private void OnHMouseMove(object sender, HSmartWindowControlWPF.HMouseEventArgsWPF e)
        {
            try
            {
                if (e == null) return;  // 添加这个检查
                UpdateMousePositionDisplay(e.Column, e.Row);
            }
            catch (Exception)
            {
            }
        }

        private void OnHMouseWheel(object sender, HSmartWindowControlWPF.HMouseEventArgsWPF e)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                ZoomInfoText = $"{CurrentZoom * 100:F0}%";
            });
        }

        private void OnHMouseClick(object sender, HSmartWindowControlWPF.HMouseEventArgsWPF e)
        {
            if (IsRoiDarwing)
            {
                //SOH点位绘制用，如需使用要写自己的实现
                var createdRoi = DrawRectangleImgPt(e.Row, e.Column, color, ROILayer.ListROIs.Count.ToString());
                IsRoiDarwing = false;

                // 触发点击ROI创建事件
                if (createdRoi != null)
                {
                    // 同时触发通用ROI创建事件
                    RoiCreated?.Invoke(this, new RoiCreatedEventArgs(
                        createdRoi,
                        e.Row,
                        e.Column));
                }
            }
        }

        /// <summary>
        /// 更新鼠标位置显示
        /// </summary>
        public void UpdateMousePositionDisplay(double col, double row)
        {
            bool inRange = col >= 0 && row >= 0 && col < _imageWidth && row < _imageHeight;

            if (inRange && _currentDisplayImage != null)
            {
                if (Monitor.TryEnter(_displayLock, 0))
                {
                    try
                    {
                        HOperatorSet.GetGrayval(_currentDisplayImage, (int)row, (int)col, out HTuple grayVal);
                        MouseInfoText = $"X: {col:F0}  Y: {row:F0}  Gray: {grayVal.I}";
                    }
                    catch
                    {
                        MouseInfoText = $"X: {col:F0}  Y: {row:F0}  Gray: -";
                    }
                    finally
                    {
                        Monitor.Exit(_displayLock);
                    }
                }
            }
            else
            {
                MouseInfoText = $"X: {col:F0}  Y: {row:F0}  Gray: -";
            }
        }

        #endregion

        #region 图像保存

        /// <summary>
        /// 保存当前图像
        /// </summary>
        public bool SaveCurrentImage(string filePath)
        {
            lock (_displayLock)
            {
                if (_currentDisplayImage == null) return false;

                try
                {
                    string ext = System.IO.Path.GetExtension(filePath).ToLower();
                    string format = ext switch
                    {
                        ".png" => "png",
                        ".jpg" or ".jpeg" => "jpeg",
                        ".tiff" or ".tif" => "tiff",
                        _ => "bmp"
                    };

                    HOperatorSet.WriteImage(_currentDisplayImage, format, 0, filePath);
                    LogService.Instance.Info($"图像已保存: {filePath}", LogSource);
                    return true;
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"保存图像失败: {ex.Message}", LogSource);
                    return false;
                }
            }
        }
        #endregion

        #region 图层渲染 - 核心方法

        /// <summary>
        /// 请求渲染
        /// </summary>
        /// <param name="fullRefresh"></param>
        public void RequestRender(bool fullRefresh = false)
        {
            RenderContext context = GetRenderContext(fullRefresh);
            RenderAllLayers(context);
        }

        /// <summary>
        /// 渲染所有图层
        /// </summary>
        private async Task RenderAllLayers(RenderContext context)
        {
            if (CurrentHWinow == null || !_isHwindowInit) return;

            // 回到UI线程显示
            await Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    // 清空窗口
                    //CurrentHWinow.ClearWindow();

                    // 按ZOrder顺序渲染各图层
                    foreach (var layer in context.Layers.OrderBy(l => l.ZOrder))
                    {
                        if (!layer.IsVisible) continue;

                        switch (layer.LayerType)
                        {
                            case DisplayLayerType.Image:
                                RenderImageLayer(layer as ImageLayer);
                                break;

                            case DisplayLayerType.Contours:
                                RenderContourLayer(layer as ContourLayer);
                                break;

                            case DisplayLayerType.Rois:
                                RenderRoiLayer(layer as ROILayer);
                                break;

                            case DisplayLayerType.Guides:
                                RenderGuideLayer(layer as GuideLayer);
                                break;

                            case DisplayLayerType.Annotations:
                                RenderAnnotationLayer(layer as AnnotationLayer);
                                break;
                        }
                    }

                    // 刷新窗口
                    //CurrentHWinow.FlushBuffer();
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"渲染图层失败: {ex.Message}", LogSource);
                }
            });
        }

        #endregion

        #region 图层渲染 - 图像图层

        /// <summary>
        /// 渲染图像图层
        /// </summary>
        private void RenderImageLayer(ImageLayer? layer)
        {
            if (layer?.Image == null || CurrentHWinow == null) return;

            lock (_displayLock)
            {
                try
                {
                    _currentDisplayImage?.Dispose();
                    _currentDisplayImage = layer?.Image.CopyObj(1, -1);

                    HOperatorSet.GetImageSize(_currentDisplayImage, out HTuple w, out HTuple h);
                    _imageWidth = w.D;
                    _imageHeight = h.D;

                    //CurrentHWinow.AttachBackgroundToWindow(_currentDisplayImage);
                    CurrentHWinow.DispObj(_currentDisplayImage);
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"设置图像失败: {ex.Message}", LogSource);
                }
            }
        }

        #endregion

        #region 图层渲染 - 轮廓图层

        /// <summary>
        /// 渲染轮廓图层
        /// </summary>
        private void RenderContourLayer(ContourLayer? layer)
        {
            if (layer == null || CurrentHWinow == null) return;

            try
            {
                foreach (var contourItem in layer.Contours)
                {
                    if (!contourItem.IsVisible || contourItem.Contour == null) continue;

                    // 设置颜色和线宽
                    CurrentHWinow.SetColor(contourItem.Color);
                    CurrentHWinow.SetLineWidth(contourItem.LineWidth);

                    // 显示轮廓
                    CurrentHWinow.DispObj(contourItem.Contour);
                }

                // 恢复默认设置
                CurrentHWinow.SetLineWidth(1);
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染轮廓图层失败: {ex.Message}", LogSource);
            }
        }

        #endregion

        #region 图层渲染 - ROI图层

        /// <summary>
        /// 渲染ROI图层
        /// </summary>
        private void RenderRoiLayer(ROILayer? layer)
        {
            if (layer == null || CurrentHWinow == null) return;

            try
            {
                foreach (var roi in layer.ListROIs)
                {
                    if (roi.IsVisible)
                    {
                        AttachROI(roi);
                        RenderRoiArrow(roi);
                    }
                    else
                    {
                        DetachROI(roi);
                        continue;
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染ROI箭头失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 渲染ROI的箭头
        /// </summary>
        private void RenderRoiArrow(RoiItem roi)
        {
            if (CurrentHWinow == null) return;

            if (roi.ArrowContour != null && roi.ArrowContour.IsInitialized())
            {
                // 箭头使用红色显示
                CurrentHWinow.SetColor(roi.DrawColor);
                CurrentHWinow.SetLineWidth(2);
                CurrentHWinow.DispObj(roi.ArrowContour);
            }
        }

        /// <summary>
        /// 绘制矩形 ROI
        /// </summary>
        public RoiItem DrawRectangle(string roiName = "")
        {
            if (ROILayer == null) return null;

            try
            {
                double centerRow = _imageHeight / 2;
                double centerCol = _imageWidth / 2;
                double halfWidth = Math.Min(_imageWidth, _imageHeight) * 0.15;
                double halfHeight = halfWidth * 0.6;

                double row1 = centerRow - halfHeight;
                double col1 = centerCol - halfWidth;
                double row2 = centerRow + halfHeight;
                double col2 = centerCol + halfWidth;
                 
                // 创建矩形 ROI（使用默认位置或图像中心）
                RoiItem rectangle = new RoiItem
                {
                    RoiName = roiName,
                    IsVisible = true,
                    RoiType = RoiType.Rectangle,
                    X = (int)col1,                    // X = Col1
                    Y = (int)row1,                    // Y = Row1
                    Width = (int)(col2 - col1),       // Width = Col2 - Col1
                    Height = (int)(row2 - row1)       // Height = Row2 - Row1
                };

                if (string.IsNullOrEmpty(roiName) )
                {
                    // 分配名称
                    AssignRoiName(rectangle);
                }

                // 添加到图层（内部会创建 DrawingObject 并附加到窗口）
                ROILayer.AddROI(rectangle);
                return rectangle;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"绘制矩形ROI失败: {ex.Message}", LogSource);
                return null;
            }
        }

        public RoiItem DrawRectangleImgPt(double ImgRow, double ImgCol, string color, string roiName = "")
        {
            if (ROILayer == null) return null;

            try
            {
                double centerRow = ImgRow;
                double centerCol = ImgCol;
                double halfWidth = 50;
                double halfHeight = 50;

                double row1 = centerRow - halfHeight;
                double col1 = centerCol - halfWidth;
                double row2 = centerRow + halfHeight;
                double col2 = centerCol + halfWidth;

                // 创建矩形 ROI（使用默认位置或图像中心）
                RoiItem rectangle = new RoiItem
                {
                    RoiName = roiName,
                    IsVisible = true,
                    RoiType = RoiType.Rectangle,
                    X = (int)col1,                    // X = Col1
                    Y = (int)row1,                    // Y = Row1
                    Width = (int)(col2 - col1),       // Width = Col2 - Col1
                    Height = (int)(row2 - row1),       // Height = Row2 - Row1
                    DrawColor = color
                };

                if (string.IsNullOrEmpty(roiName))
                {
                    // 分配名称
                    AssignRoiName(rectangle);
                }

                // 添加到图层（内部会创建 DrawingObject 并附加到窗口）
                ROILayer.AddROI(rectangle);
                return rectangle;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"绘制矩形ROI失败: {ex.Message}", LogSource);
                return null;
            }
        }

        public RoiItem DrawRectangle2(string roiName = "")
        {
            if (ROILayer == null) return null;

            try
            {
                double centerRow = _imageHeight / 2;
                double centerCol = _imageWidth / 2;
                double halfWidth = Math.Min(_imageWidth, _imageHeight) * 0.15;
                double halfHeight = halfWidth * 0.6;

                // 创建矩形 ROI（使用默认位置或图像中心）
                RoiItem rectangle = new RoiItem                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                 
                {
                    RoiName = roiName,
                    IsVisible = true,
                    RoiType = RoiType.RotatedRectangle,
                    Row = centerRow,
                    Col = centerCol,
                    Length1 = halfWidth,
                    Length2 = halfHeight
                };

                if (string.IsNullOrEmpty(roiName))
                {
                    // 分配名称
                    AssignRoiName(rectangle);
                }

                // 添加到图层（内部会创建 DrawingObject 并附加到窗口）
                ROILayer.AddROI(rectangle);
                ROILayer.MarkDirty();
                RequestRender();
                return rectangle;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"绘制矩形ROI失败: {ex.Message}", LogSource);
                return null;
            }
        }

        public RoiItem DrawCircle(string roiName ="")
        {
            if (ROILayer == null) return null;

            try
            {
                double centerRow = _imageHeight / 2;
                double centerCol = _imageWidth / 2;
                double halfWidth = Math.Min(_imageWidth, _imageHeight) * 0.15;

                // 创建矩形 ROI（使用默认位置或图像中心）
                RoiItem circle = new RoiItem
                {
                    IsVisible = true,
                    RoiType = RoiType.Circle,
                    Row = centerRow,
                    Col = centerCol,
                    Radius = halfWidth
                };
                if (string.IsNullOrEmpty(roiName))
                {
                    // 分配名称
                    AssignRoiName(circle);
                }

                // 添加到图层（内部会创建 DrawingObject 并附加到窗口）
                ROILayer.AddROI(circle);
                return circle;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"绘制矩形ROI失败: {ex.Message}", LogSource);
                return null;
            }
        }

        public RoiItem DrawEllipse(string roiName  ="")
        {
            if (ROILayer == null) return null;

            try
            {
                double centerRow = _imageHeight / 2;
                double centerCol = _imageWidth / 2;
                double halfWidth = Math.Min(_imageWidth, _imageHeight) * 0.15;
                double halfHeight = halfWidth * 0.6;
                // 创建矩形 ROI（使用默认位置或图像中心）
                RoiItem ellipse = new RoiItem
                {
                    IsVisible = true,
                    RoiType = RoiType.Ellipse,
                    Row = centerRow,
                    Col = centerCol,
                    Radius1 = halfWidth,
                    Radius2 = halfHeight
                };

                if (string.IsNullOrEmpty(roiName))
                {
                    // 分配名称
                    AssignRoiName(ellipse);
                }

                // 添加到图层（内部会创建 DrawingObject 并附加到窗口）
                ROILayer.AddROI(ellipse);
                return ellipse;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"绘制矩形ROI失败: {ex.Message}", LogSource);
                return null;
            }
        }

        public void ClearROIs()
        {
            ROILayer?.ClearROIs();
        }

        /// <summary>
        /// roi命名
        /// </summary>
        /// <param name="roi"></param>
        public void AssignRoiName(RoiItem roi)
        {

            if (string.IsNullOrEmpty(roi.RoiName))
            {
                string baseName = roi.RoiType switch
                {
                    RoiType.Rectangle => "矩形",
                    RoiType.RotatedRectangle => "旋转矩形",
                    RoiType.Circle => "圆形",
                    RoiType.Ellipse => "椭圆",
                    _ => "ROI"
                };
                if (GetLayer(DisplayLayerType.Rois) is ROILayer roiLayer)
                {
                    int roiindex = roiLayer.ListROIs.Count;
                    roi.RoiName = $"{baseName}_{roiindex}";
                    string originalName = roi.RoiName;
                    int suffix = 1;
                    while (roiLayer.ListROIs.Any(r => r.RoiName == roi.RoiName))
                    {
                        roi.RoiName = $"{originalName}_{suffix++}";
                    }
                }
            }
        }

        /// <summary>
        /// 根据外部传入ROI的List，重新调用DrawRectangleImgPt进行ROI创建，因为没有序列化绘制对象，
        /// 所以只能通过重新创建ROI的方式来达到复显的目的，当然也可以自己实现序列化绘制对象来达到目的，这里只是提供一个简单的方案
        /// </summary>
        /// <param name="roi"></param>

        public void InitDrawRoi(List<RoiItem> RoiItems)
        {
            //先清除现有ROI
            ROILayer.Clear();

            // 根据外部传入的ROI列表重新创建ROI
            if (RoiItems != null && RoiItems.Count > 0)
            {
                foreach (var roiItem in RoiItems)
                {
                    if (roiItem == null) continue;
                    DrawRectangleImgPt(roiItem.CenterRow, roiItem.CenterCol, roiItem.DrawColor, roiItem.RoiName);
                }

                // 标记ROI图层需要重绘
                ROILayer.MarkDirty();
                // 请求重新渲染
                RequestRender();
            }
        }
        /// <summary>
        /// 指定ROI附加显示出来
        /// </summary>
        /// <param name="roi"></param>
        public void AttachROI(RoiItem roi)
        {
            ROILayer.AttachROI(roi);
        }

        /// <summary>
        /// 指定ROI隐藏
        /// </summary>
        /// <param name="roi"></param>
        public void DetachROI(RoiItem roi)
        {
            ROILayer.DetachROI(roi);
        }

        public void ManualMoveRoi()
        {
            ROILayer.SelectedROI.ManualMoveRoi();
            ROILayer.MarkDirty();
            RequestRender();
        }
        #endregion

        #region 图层渲染 - 辅助线图层

        /// <summary>
        /// 渲染辅助线图层
        /// </summary>
        private void RenderGuideLayer(GuideLayer? layer)
        {
            if (layer == null || CurrentHWinow == null) return;

            try
            {
                // 渲染十字线
                if (layer.ShowCrosshair)
                {
                    RenderCrosshair(layer);
                }

                // 渲染网格线
                if (layer.ShowGrid)
                {
                    RenderGrid(layer);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染辅助线图层失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 渲染十字线
        /// </summary>
        private void RenderCrosshair(GuideLayer layer)
        {
            if (CurrentHWinow == null || _imageWidth <= 0 || _imageHeight <= 0) return;

            try
            {
                CurrentHWinow.SetColor(layer.CrosshairColor);
                CurrentHWinow.SetLineWidth(1);
                CurrentHWinow.SetLineStyle(new HTuple());  // 实线

                double centerRow, centerCol;

                // 如果设置了中心位置则使用，否则使用图像中心
                if (layer.RowColumn != null && layer.RowColumn.Row > 0 && layer.RowColumn.Column > 0)
                {
                    centerRow = layer.RowColumn.Row;
                    centerCol = layer.RowColumn.Column;
                }
                else
                {
                    centerRow = _imageHeight / 2;
                    centerCol = _imageWidth / 2;
                }

                // 水平线
                CurrentHWinow.DispLine(centerRow, 0, centerRow, _imageWidth - 1);

                // 垂直线
                CurrentHWinow.DispLine(0, centerCol, _imageHeight - 1, centerCol);

                // 恢复线宽
                CurrentHWinow.SetLineWidth(1);
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染十字线失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 渲染网格线
        /// </summary>
        private void RenderGrid(GuideLayer layer)
        {
            if (CurrentHWinow == null || _imageWidth <= 0 || _imageHeight <= 0) return;

            try
            {
                CurrentHWinow.SetColor(layer.GridColor);
                CurrentHWinow.SetLineWidth(1);
                CurrentHWinow.SetLineStyle(new HTuple());  // 实线

                int rows = Math.Max(1, layer.GridRows);
                int cols = Math.Max(1, layer.GridCols);

                double rowStep = _imageHeight / (rows + 1);
                double colStep = _imageWidth / (cols + 1);

                // 绘制水平网格线
                for (int i = 1; i <= rows; i++)
                {
                    double y = i * rowStep;
                    CurrentHWinow.DispLine(y, 0, y, _imageWidth - 1);
                }

                // 绘制垂直网格线
                for (int j = 1; j <= cols; j++)
                {
                    double x = j * colStep;
                    CurrentHWinow.DispLine(0, x, _imageHeight - 1, x);
                }

                // 恢复实线
                CurrentHWinow.SetLineStyle(new HTuple());
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染网格线失败: {ex.Message}", LogSource);
            }
        }

        #endregion

        #region 图层渲染 - 标注图层

        /// <summary>
        /// 渲染标注图层
        /// </summary>
        private void RenderAnnotationLayer(AnnotationLayer? layer)
        {
            if (layer == null || CurrentHWinow == null) return;

            try
            {
                foreach (var annotation in layer.Annotations)
                {
                    if (!annotation.IsVisible) continue;

                    RenderSingleAnnotation(annotation);
                }

                // 恢复默认设置
                CurrentHWinow.SetLineWidth(1);
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染标注图层失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 渲染单个标注
        /// </summary>
        private void RenderSingleAnnotation(AnnotationItem annotation)
        {
            if (CurrentHWinow == null) return;

            try
            {
                CurrentHWinow.SetColor(annotation.Color);
                CurrentHWinow.SetLineWidth(annotation.LineWidth);

                switch (annotation.Type)
                {
                    case AnnotationType.Text:
                        RenderTextAnnotation(annotation);
                        break;

                    case AnnotationType.Cross:
                        RenderCrossAnnotation(annotation);
                        break;

                    case AnnotationType.Arrow:
                        RenderArrowAnnotation(annotation);
                        break;

                    case AnnotationType.Circle:
                        RenderCircleAnnotation(annotation);
                        break;

                    case AnnotationType.Line:
                        RenderLineAnnotation(annotation);
                        break;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染标注失败: {annotation.Type}, {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 渲染文本标注
        /// </summary>
        private void RenderTextAnnotation(AnnotationItem annotation)
        {
            if (CurrentHWinow == null || string.IsNullOrEmpty(annotation.Text)) return;

            try
            {
                // 设置字体
                try
                {
                    CurrentHWinow.SetFont($"-Consolas-{annotation.FontSize}-*-*-*-*-*");
                }
                catch
                {
                    // 如果字体设置失败，使用默认字体
                }

                if (annotation.ShowBox)
                {
                    // 带背景框的文本
                    RenderTextWithBox(annotation);
                }
                else
                {
                    // 普通文本
                    CurrentHWinow.SetTposition((int)annotation.Row, (int)annotation.Column);
                    CurrentHWinow.WriteString(annotation.Text);
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染文本标注失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 渲染带背景框的文本
        /// </summary>
        private void RenderTextWithBox(AnnotationItem annotation)
        {
            if (CurrentHWinow == null) return;

            try
            {
                // 使用disp_message替代方案
                // 估算文本框大小
                int textLength = annotation.Text.Length;
                int boxWidth = textLength * annotation.FontSize / 2 + 10;
                int boxHeight = annotation.FontSize + 8;

                // 绘制背景框
                string originalColor = annotation.Color;
                CurrentHWinow.SetColor("black");
                CurrentHWinow.SetDraw("fill");
                CurrentHWinow.DispRectangle1(
                    annotation.Row - 2,
                    annotation.Column - 2,
                    annotation.Row + boxHeight,
                    annotation.Column + boxWidth);

                // 恢复颜色绘制文本
                CurrentHWinow.SetColor(originalColor);
                CurrentHWinow.SetDraw("margin");
                CurrentHWinow.SetTposition((int)annotation.Row + 2, (int)annotation.Column + 2);
                CurrentHWinow.WriteString(annotation.Text);
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染带框文本失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 渲染十字标注
        /// </summary>
        private void RenderCrossAnnotation(AnnotationItem annotation)
        {
            if (CurrentHWinow == null) return;

            try
            {
                double size = annotation.Radius > 0 ? annotation.Radius : 20;
                double row = annotation.Row;
                double col = annotation.Column;

                // 绘制十字
                CurrentHWinow.DispLine(row - size, col, row + size, col);
                CurrentHWinow.DispLine(row, col - size, row, col + size);
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染十字标注失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 渲染箭头标注
        /// </summary>
        private void RenderArrowAnnotation(AnnotationItem annotation)
        {
            if (CurrentHWinow == null) return;

            try
            {
                double row1 = annotation.Row;
                double col1 = annotation.Column;
                double row2 = annotation.Row2;
                double col2 = annotation.Column2;
                double headLength = annotation.HeadLength;
                double headWidth = annotation.HeadWidth;

                // 绘制箭头主体线
                CurrentHWinow.DispLine(row1, col1, row2, col2);

                // 计算箭头头部
                double angle = Math.Atan2(col2 - col1, row2 - row1);
                double arrowAngle1 = angle + Math.PI - Math.PI / 6;
                double arrowAngle2 = angle + Math.PI + Math.PI / 6;

                double arrow1Row = row2 + headLength * Math.Cos(arrowAngle1);
                double arrow1Col = col2 + headLength * Math.Sin(arrowAngle1);
                double arrow2Row = row2 + headLength * Math.Cos(arrowAngle2);
                double arrow2Col = col2 + headLength * Math.Sin(arrowAngle2);

                // 绘制箭头头部
                CurrentHWinow.DispLine(row2, col2, arrow1Row, arrow1Col);
                CurrentHWinow.DispLine(row2, col2, arrow2Row, arrow2Col);
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染箭头标注失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 渲染圆形标注
        /// </summary>
        private void RenderCircleAnnotation(AnnotationItem annotation)
        {
            if (CurrentHWinow == null) return;

            try
            {
                CurrentHWinow.SetDraw("margin");
                CurrentHWinow.DispCircle(annotation.Row, annotation.Column, annotation.Radius);
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染圆形标注失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 渲染线段标注
        /// </summary>
        private void RenderLineAnnotation(AnnotationItem annotation)
        {
            if (CurrentHWinow == null) return;

            try
            {
                CurrentHWinow.DispLine(annotation.Row, annotation.Column, annotation.Row2, annotation.Column2);
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染线段标注失败: {ex.Message}", LogSource);
            }
        }

        #endregion

        #region 公共方法 - 辅助线控制

        /// <summary>
        /// 设置十字线显示
        /// </summary>
        public void SetCrosshair(bool show)
        {
            DisplayLayer layer = GetLayer(DisplayLayerType.Guides);
            if (layer is GuideLayer guideLayer)
            {
                guideLayer.SetCrosshair(show);
                RequestRender();
                LogService.Instance.Debug($"十字线显示: {show}", LogSource);
            }
        }

        /// <summary>
        /// 切换十字线显示
        /// </summary>
        public void ToggleCrosshair()
        {
            DisplayLayer layer = GetLayer(DisplayLayerType.Guides);
            if (layer is GuideLayer guideLayer)
            {
                guideLayer.SetCrosshair(!guideLayer.ShowCrosshair);
                LogService.Instance.Debug($"切换十字线显示: {guideLayer.ShowCrosshair}", LogSource);
                RequestRender();
            }

        }

        /// <summary>
        /// 设置十字线中心位置
        /// </summary>
        public void SetCrosshairCenter(double row, double column)
        {
            DisplayLayer layer = GetLayer(DisplayLayerType.Guides);
            if (layer is GuideLayer guideLayer)
            {
                guideLayer.SetCrosshairCenterPos(row, column);
                LogService.Instance.Debug($"设置十字中心位置: {guideLayer.ShowCrosshair}", LogSource);
                RequestRender();
            }

        }

        /// <summary>
        /// 设置网格线显示
        /// </summary>
        public void SetGrid(bool show, string? color = null, int? rows = null, int? cols = null)
        {
            DisplayLayer layer = GetLayer(DisplayLayerType.Guides);
            if (layer is GuideLayer guideLayer)
            {
                guideLayer.SetGrid(show, color, rows, cols);
                LogService.Instance.Debug($"网格线显示: {show}, 颜色: {color ?? guideLayer.GridColor}, 行: {rows ?? guideLayer.GridRows}, 列: {cols ?? guideLayer.GridCols}", LogSource);
                RequestRender();
            }

        }

        /// <summary>
        /// 切换网格线显示
        /// </summary>
        public void ToggleGrid()
        {
            DisplayLayer layer = GetLayer(DisplayLayerType.Guides);
            if (layer is GuideLayer guideLayer)
            {
                guideLayer.SetGrid(!guideLayer.ShowGrid);
                LogService.Instance.Debug($"切换网格线显示: {guideLayer.ShowGrid}", LogSource);
                RequestRender();
            }

        }

        #endregion

        #region 公共方法 - 标注控制

        /// <summary>
        /// 添加文本标注
        /// </summary>
        public void AddTextAnnotation(string text, double row, double column, string color = "green", bool showBox = false)
        {
            AddAnnotation(new AnnotationItem
            {
                Type = AnnotationType.Text,
                Text = text,
                Row = row,
                Column = column,
                Color = color,
                ShowBox = showBox
            });
        }

        public void AddAnnotation(AnnotationItem annotation)
        {
            if (annotation == null) return;

            var ann = GetLayer(DisplayLayerType.Annotations);
            if (ann is AnnotationLayer annotationLayer)
            {
                annotationLayer.AddAnnotation(annotation);
                RequestRender();
            }
        }

        /// <summary>
        /// 添加十字标注
        /// </summary>
        public void AddCrossAnnotation(double row, double column, double size = 20, string color = "red")
        {
            AddAnnotation(new AnnotationItem
            {
                Type = AnnotationType.Cross,
                Row = row,
                Column = column,
                Radius = size,
                Color = color
            });
        }

        /// <summary>
        /// 添加箭头标注
        /// </summary>
        public void AddArrowAnnotation(double row1, double col1, double row2, double col2, double headLength = 10, double headWidth = 5, string color = "green")
        {
            AddAnnotation(new AnnotationItem
            {
                Type = AnnotationType.Arrow,
                Row = row1,
                Column = col1,
                Row2 = row2,
                Column2 = col2,
                Color = color
            });
        }

        /// <summary>
        /// 添加圆形标注
        /// </summary>
        public void AddCircleAnnotation(double row, double column, double radius, string color = "green")
        {
            AddAnnotation(new AnnotationItem
            {
                Type = AnnotationType.Circle,
                Row = row,
                Column = column,
                Radius = radius,
                Color = color
            });
        }

        /// <summary>
        /// 添加线段标注
        /// </summary>
        public void AddLineAnnotation(double row1, double col1, double row2, double col2, string color = "green", int lineWidth = 1)
        {
            AddAnnotation(new AnnotationItem
            {
                Type = AnnotationType.Line,
                Row = row1,
                Column = col1,
                Row2 = row2,
                Column2 = col2,
                Color = color,
                LineWidth = lineWidth
            });
        }

        /// <summary>
        /// 清除所有标注
        /// </summary>
        public void ClearAnnotations()
        {
            var layer = GetLayer(DisplayLayerType.Annotations);
            if (layer is AnnotationLayer annotationLayer)
            {
                annotationLayer.ClearAnnotations();
                RequestRender();
            }

        }

        /// <summary>
        /// 清除指定分组的标注
        /// </summary>
        public void ClearAnnotations(string group)
        {
            if (string.IsNullOrEmpty(group)) return;


            var layer = GetLayer(DisplayLayerType.Annotations);
            if (layer is AnnotationLayer annotationLayer)
            {
                var toRemove = annotationLayer.Annotations.Where(a => a.Group == group).ToList();

                foreach (var a in toRemove)
                {
                    annotationLayer.Annotations.Remove(a);
                }

                if (toRemove.Count > 0)
                {
                    layer.MarkDirty();
                    RequestRender();
                    LogService.Instance.Debug($"清除分组 '{group}' 的标注，共 {toRemove.Count} 个", LogSource);
                }
            }

        }

        #endregion

        #region 公共方法 - 轮廓控制

        /// <summary>
        /// 添加轮廓
        /// </summary>
        public void AddContour(HObject contour, string color = "green", int lineWidth = 1, string? group = null)
        {
            if (contour == null) return;

            var item = new ContourItem
            {
                Contour = contour.CopyObj(1, -1),
                Color = color,
                LineWidth = lineWidth,
                Group = group ?? "default"
            };
            AddContour(item);
        }

        /// <summary>
        /// 添加轮廓到显示
        /// </summary>
        /// <param name="contourItem">轮廓参数类</param>
        public void AddContour(ContourItem contourItem)
        {
            if (contourItem == null) return;
            var layer = GetLayer(DisplayLayerType.Contours);
            if (layer is ContourLayer contourLayer)
            {
                contourLayer.AddContour(contourItem);
                RequestRender();
            }
        }


        /// <summary>
        /// 清除所有轮廓
        /// </summary>
        public void ClearContours()
        {
            var layer = GetLayer(DisplayLayerType.Contours);
            if (layer is ContourLayer contourLayer)
            {
                contourLayer.ClearContours();
                RequestRender();
                LogService.Instance.Debug("清除所有轮廓", LogSource);
            }
        }

        /// <summary>
        /// 清除指定分组的轮廓
        /// </summary>
        public void ClearContours(string group)
        {
            if (string.IsNullOrEmpty(group)) return;

            var layer = GetLayer(DisplayLayerType.Contours);
            if (layer is ContourLayer contourLayer)
            {
                var toRemove = contourLayer.Contours.Where(c => c.Group == group).ToList();
                foreach (var c in toRemove)
                {
                    c.Dispose();
                    contourLayer.Contours.Remove(c);
                }
                if (toRemove.Count > 0)
                {
                    layer.MarkDirty();
                    RequestRender();
                }
            }

        }

        /// <summary>
        /// 设置轮廓可见性
        /// </summary>
        public void SetContoursVisible(string group, bool visible)
        {
            if (string.IsNullOrEmpty(group)) return;

            var layer = GetLayer(DisplayLayerType.Contours);
            if (layer is ContourLayer contourLayer)
            {
                var toRemove = contourLayer.Contours.Where(c => c.Group == group).ToList();

                foreach (var c in toRemove)
                {
                    c.Dispose();
                    contourLayer.Contours.Remove(c);
                }

                if (toRemove.Count > 0)
                {
                    layer.MarkDirty();
                    RequestRender();
                    LogService.Instance.Debug($"清除分组 '{group}' 的轮廓，共 {toRemove.Count} 个", LogSource);
                }
            }
        }

        #endregion

        #region 公共方法 - 图层控制

        /// <summary>
        /// 获取需要渲染的参数对象
        /// </summary>
        /// <param name="fullRefresh"></param>
        /// <returns></returns>
        public RenderContext GetRenderContext(bool fullRefresh = false)
        {
            var layer = GetLayer(DisplayLayerType.Image);

            ImageLayer imageLayer = new ImageLayer();
            if (layer is ImageLayer imageL)
            {
                imageLayer = imageL;
            }
            imageLayer.MarkDirty();


            var Guides = GetLayer(DisplayLayerType.Guides);
            if (Guides is GuideLayer guideLayer)
            {
                if (guideLayer.ShowCrosshair || guideLayer.ShowGrid)
                {
                    guideLayer.MarkDirty();
                }
            }

            var context = new RenderContext
            {
                FullRefresh = fullRefresh,
                ImageWidth = (int)_imageWidth,
                ImageHeight = (int)_imageHeight,
                Layers = Layers.Values
                    .Where(l => l.IsVisible && (fullRefresh || l.IsDirty))
                    .OrderBy(l => l.ZOrder)
                    .ToList()
            };

            // 清除脏标记 -> 标记为已重绘
            if (!fullRefresh)
            {
                foreach (var layers in context.Layers)
                {
                    layers.MarkClean();
                }
            }

            return context;
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_imageWidth > 0)
            {
                ZoomInfoText = $"{CurrentZoom * 100:F0}%";
            }
        }
        #endregion

        #region 公共方法 - 综合控制

        /// <summary>
        /// 清除所有显示内容
        /// </summary>
        public void ClearAll()
        {
            foreach (var layer in Layers.Values)
            {
                layer.Clear();
            }

            lock (_displayLock)
            {
                _currentDisplayImage?.Dispose();
                _currentDisplayImage = null;
            }

            _imageWidth = 0;
            _imageHeight = 0;

            ClearWindow();
        }


        /// <summary>
        /// 初始化图层字典
        /// </summary>
        private void InitializeLayers()
        {
            if (Layers == null)
            {
                ROILayers = new ROILayer();
                Layers = new Dictionary<DisplayLayerType, DisplayLayer>
                {
                    { DisplayLayerType.Image, new ImageLayer() },
                    { DisplayLayerType.Contours, new ContourLayer() },
                    { DisplayLayerType.Rois, ROILayers},
                    { DisplayLayerType.Guides, new GuideLayer() },
                    { DisplayLayerType.Annotations, new AnnotationLayer() }
                };

                // 统一订阅所有图层的变化事件
                foreach (var layer in Layers.Values)
                {
                    layer.LayerContentChanged += OnLayerContentChanged;
                }
            }
        }

        private void OnLayerContentChanged(object? sender, EventArgs e)
        {
            RequestRender();
        }


        /// <summary>
        /// 自适应窗口
        /// </summary>
        public void FitToWindow()
        {
            if (CurrentHWinow == null || _imageWidth <= 0 || _imageHeight <= 0) return;
            Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    CurrentHWinow.SetPart(0, 0, _imageHeight - 1, _imageWidth - 1);
                    ZoomInfoText = $"{CurrentZoom * 100:F0}%";
                    RequestRender();
                }
                catch (Exception ex)
                {
                    LogService.Instance.Debug($"自适应窗口失败: {ex.Message}", LogSource);
                }
            });
        }

        /// <summary>
        /// 1:1显示
        /// </summary>
        public void Zoom1To1()
        {
            if (CurrentHWinow == null || _imageWidth <= 0 || _imageHeight <= 0) return;

            Dispatcher.InvokeAsync(() =>
            {
                try
                {
                    double windowWidth = HalconWindow.ActualWidth > 0 ? HalconWindow.ActualWidth : 640;
                    double windowHeight = HalconWindow.ActualHeight > 0 ? HalconWindow.ActualHeight : 480;

                    double centerRow = _imageHeight / 2;
                    double centerCol = _imageWidth / 2;

                    double row1 = centerRow - windowHeight / 2;
                    double col1 = centerCol - windowWidth / 2;
                    double row2 = centerRow + windowHeight / 2;
                    double col2 = centerCol + windowWidth / 2;

                    CurrentHWinow.SetPart(row1, col1, row2, col2);
                    ZoomInfoText = "100%";

                    RequestRender();
                }
                catch (Exception ex)
                {
                    LogService.Instance.Debug($"1:1显示失败: {ex.Message}", LogSource);
                }
            });

        }

        /// <summary>
        /// 清除窗口
        /// </summary>
        public void ClearWindow()
        {
            if (CurrentHWinow == null) return;
            try
            {
                CurrentHWinow.ClearWindow();
                CurrentHWinow.SetPart(0, 0, -1, -1);
            }
            catch { }
        }
        #endregion

        #region 图层管理
        /// <summary>
        /// 获取字典里面的图层类型
        /// </summary>
        /// <param name="layerType">显示图层类型</param>
        /// <returns></returns>
        public DisplayLayer? GetLayer(DisplayLayerType layerType)
        {
            if (Layers == null || !Layers.ContainsKey(layerType))
            {
                return null;
            }
            return Layers[layerType];
        }


        /// <summary>
        /// 设置指定的图层类型是否显示
        /// </summary>
        /// <param name="layerType"></param>
        /// <param name="visible"></param>
        public void SetLayerVisible(DisplayLayerType layerType, bool visible)
        {
            var layer = Layers[layerType];
            if (layer.IsVisible != visible)
            {
                layer.IsVisible = visible;
                layer.MarkDirty();
                RequestRender();
            }
        }


        /// <summary>
        /// 获取指定图层类型的可见性
        /// </summary>
        /// <param name="layerType"></param>
        /// <returns></returns>
        public bool GetLayerVisible(DisplayLayerType layerType)
        {
            return Layers[layerType].IsVisible;
        }


        /// <summary>
        /// 指定类型设置为需要重绘
        /// </summary>
        /// <param name="layerType"></param>
        public void MarkLayerDirty(DisplayLayerType layerType)
        {
            Layers[layerType].MarkDirty();
        }


        /// <summary>
        /// 设置所有图层为需要重绘
        /// </summary>
        public void MarkAllLayersDirty()
        {

            foreach (var layer in Layers.Values)
            {
                layer.MarkDirty();
            }
        }


        /// <summary>
        /// 自适应显示图像（保持宽高比，不拉伸）
        /// </summary>
        public void ImageToWindow()
        {

            double windowWidth = HalconWindow.ActualWidth;
            double windowHeight = HalconWindow.ActualHeight;

            double imageHeight = _imageHeight;
            double imageWidth = _imageWidth;

            if (imageWidth <= 0 || imageHeight <= 0 ||
                windowWidth <= 0 || windowHeight <= 0)
                return;

            // 计算宽高比
            double imageRatio = (double)imageWidth / imageHeight;
            double windowRatio = windowWidth / windowHeight;

            double row1, col1, row2, col2;

            if (imageRatio >= windowRatio)
            {
                // 图像更"宽"，以宽度为基准适配，上下会有空白
                // 计算在图像坐标系中，窗口实际需要显示的高度
                double extendedHeight = imageWidth / windowRatio;
                double deltaHeight = (extendedHeight - imageHeight) / 2.0;

                row1 = -deltaHeight;                    // 负值表示图像上方的空白区域
                row2 = imageHeight - 1 + deltaHeight;   // 超出图像高度表示下方空白
                col1 = 0;
                col2 = imageWidth - 1;
            }
            else
            {
                // 图像更"高"，以高度为基准适配，左右会有空白
                double extendedWidth = imageHeight * windowRatio;
                double deltaWidth = (extendedWidth - imageWidth) / 2.0;

                row1 = 0;
                row2 = imageHeight - 1;
                col1 = -deltaWidth;                     // 负值表示图像左边的空白区域
                col2 = imageWidth - 1 + deltaWidth;     // 超出图像宽度表示右边空白
            }

            CurrentHWinow.SetPart(row1, col1, row2, col2);
        }
        #endregion
    }
}