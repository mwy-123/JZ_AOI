using CommunityToolkit.Mvvm.Messaging;
using HalconDotNet;
using HandyControl.Controls;
using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Camera;
using OpenCvSharp;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Point = System.Windows.Point;
using Size = System.Windows.Size;

namespace JZNB.AOI.Controls.Views.Camera
{
    public delegate void ToCreateEventHandler(RoiDrawRequest request);
    /// <summary>
    /// 图像显示模块
    /// </summary>
    public partial class ImageDisplayView : UserControl
    {
        #region 私有字段

        /// <summary>
        /// Halcon窗口是否已初始化
        /// </summary>
        private bool _isHwindowInit;

        /// <summary>
        /// 当前显示的图像引用
        /// </summary>
        private HObject? _currentDisplayImage;

        /// <summary>
        /// 显示锁对象
        /// </summary>
        private readonly object _displayLock = new();

        /// <summary>
        /// 图像宽度（像素）
        /// </summary>
        private double _internalImageWidth;

        /// <summary>
        /// 图像高度（像素）
        /// </summary>
        private double _internalImageHeight;


        /// <summary>
        /// 是否正在绘制ROI（内部状态）
        /// </summary>
        private bool _isDrawingRoiInternal;

        /// <summary>
        /// 当前绘制的ROI类型
        /// </summary>
        private RoiType _currentRoiType;

        /// <summary>
        /// 当前绘制颜色
        /// </summary>
        private string _currentDrawColor = "green";

        /// <summary>
        /// 当前绘制请求ID
        /// </summary>
        private Guid _currentRequestId;

        private string currentRequestSource;

        /// <summary>
        /// 是否是第一张图像
        /// </summary>
        private bool _isFirstImage = true;

        /// <summary>
        /// 是否已注册消息
        /// </summary>
        private bool _isMessagesRegistered;

        //*******************************十字线与网格线//*******************************
        /// <summary>
        /// 是否显示十字线
        /// </summary>
        private bool showCrosshair;

        /// <summary>
        /// 是否显示网格线
        /// </summary>
        private bool showGrid;

        /// <summary>
        /// 十字线颜色
        /// </summary>
        private string crosshairColor = "red";

        /// <summary>
        /// 网格线颜色
        /// </summary>
        private string gridColor = "red";

        /// <summary>
        /// 网格行数
        /// </summary>
        private int gridRows = 8;

        /// <summary>
        /// 网格列数
        /// </summary>
        private int gridCols = 8;
        #endregion

        #region 日志标识

        public string LogSource => "ImageDisplayView";

        #endregion

        #region 公共属性

        public event ToCreateEventHandler ToCreateEventHandler;

        public void OnToCreateEvent(RoiDrawRequest request)
        {
            ToCreateEventHandler?.Invoke(request);
        }

        public RoiItem LastRoiTtem { get; set; }
        /// <summary>
        /// 当前缩放比例
        /// </summary>
        public double CurrentZoom
        {
            get
            {
                if (HWindow == null || _internalImageWidth <= 0) return 1.0;
                try
                {
                    HWindow.GetPart(out HTuple row1, out HTuple col1, out HTuple row2, out HTuple col2);
                    double visibleWidth = col2.D - col1.D;
                    if (visibleWidth <= 0) return 1.0;
                    return _internalImageWidth / visibleWidth;
                }
                catch
                {
                    return 1.0;
                }
            }
        }


        /// <summary>
        /// 获取HWindow对象
        /// </summary>
        public HWindow? HWindow => HalconWindow?.HalconWindow;

        /// <summary>
        /// 获取Halcon控件
        /// </summary>
        public HSmartWindowControlWPF HalconWindowControl => HalconWindow;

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

        #endregion

        #region 依赖属性 - 十字线和网格线

        /// <summary>
        /// 是否显示十字线
        /// </summary>
        public static readonly DependencyProperty ShowCrosshairProperty =
            DependencyProperty.Register(
                nameof(ShowCrosshair),
                typeof(bool),
                typeof(ImageDisplayView),
                new FrameworkPropertyMetadata(false,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnShowCrosshairChanged));

        public bool ShowCrosshair
        {
            get => (bool)GetValue(ShowCrosshairProperty);
            set => SetValue(ShowCrosshairProperty, value);
        }

        private static void OnShowCrosshairChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ImageDisplayView view)
            {
                view.showCrosshair = (bool)e.NewValue;
                view.RenderFrame(useFlush: true);
                LogService.Instance.Debug($"十字线显示状态: {view.showCrosshair}", view.LogSource);
            }
        }

        /// <summary>
        /// 是否显示网格线
        /// </summary>
        public static readonly DependencyProperty ShowGridProperty =
            DependencyProperty.Register(
                nameof(ShowGrid),
                typeof(bool),
                typeof(ImageDisplayView),
                new FrameworkPropertyMetadata(false,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnShowGridChanged));

        public bool ShowGrid
        {
            get => (bool)GetValue(ShowGridProperty);
            set => SetValue(ShowGridProperty, value);
        }

        private static void OnShowGridChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ImageDisplayView view)
            {
                view.showGrid = (bool)e.NewValue;
                view.RenderFrame(useFlush: true);
                LogService.Instance.Debug($"网格线显示状态: {view.ShowGrid}", view.LogSource);
            }
        }

        /// <summary>
        /// 十字线颜色
        /// </summary>
        public static readonly DependencyProperty CrosshairColorProperty =
            DependencyProperty.Register(
                nameof(CrosshairColor),
                typeof(string),
                typeof(ImageDisplayView),
                new PropertyMetadata("red", OnCrosshairColorChanged));

        public string CrosshairColor
        {
            get => (string)GetValue(CrosshairColorProperty);
            set => SetValue(CrosshairColorProperty, value);
        }

        private static void OnCrosshairColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ImageDisplayView view)
            {
                view.crosshairColor = e.NewValue as string ?? "red";
                if (view.showCrosshair)
                    view.RenderFrame(useFlush: true);
            }
        }

        /// <summary>
        /// 网格线颜色
        /// </summary>
        public static readonly DependencyProperty GridColorProperty =
            DependencyProperty.Register(
                nameof(GridColor),
                typeof(string),
                typeof(ImageDisplayView),
                new PropertyMetadata("red", OnGridColorChanged));

        public string GridColor
        {
            get => (string)GetValue(GridColorProperty);
            set => SetValue(GridColorProperty, value);
        }

        private static void OnGridColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ImageDisplayView view)
            {
                view.gridColor = e.NewValue as string ?? "red";
                if (view.showGrid)
                    view.RenderFrame(useFlush: true);
            }
        }

        /// <summary>
        /// 网格行数
        /// </summary>
        public static readonly DependencyProperty GridRowsProperty =
            DependencyProperty.Register(
                nameof(GridRows),
                typeof(int),
                typeof(ImageDisplayView),
                new PropertyMetadata(3, OnGridConfigChanged));

        public int GridRows
        {
            get => (int)GetValue(GridRowsProperty);
            set => SetValue(GridRowsProperty, value);
        }

        /// <summary>
        /// 网格列数
        /// </summary>
        public static readonly DependencyProperty GridColsProperty =
            DependencyProperty.Register(
                nameof(GridCols),
                typeof(int),
                typeof(ImageDisplayView),
                new PropertyMetadata(3, OnGridConfigChanged));

        public int GridCols
        {
            get => (int)GetValue(GridColsProperty);
            set => SetValue(GridColsProperty, value);
        }

        private static void OnGridConfigChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ImageDisplayView view)
            {
                view.gridRows = view.GridRows;
                view.gridCols = view.GridCols;
                if (view.showGrid)
                    view.RenderFrame(useFlush: true);
            }
        }

        #endregion

        #region 依赖属性 - 状态

        public static readonly DependencyProperty IsConnectedProperty =
            DependencyProperty.Register(
                nameof(IsConnected),
                typeof(bool),
                typeof(ImageDisplayView),
                new PropertyMetadata(false));

        public bool IsConnected
        {
            get { return (bool)GetValue(IsConnectedProperty); }
            set { SetValue(IsConnectedProperty, value); }
        }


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

        public static readonly DependencyProperty IsGrabbingProperty =
            DependencyProperty.Register(
                nameof(IsGrabbing),
                typeof(bool),
                typeof(ImageDisplayView),
                new PropertyMetadata(false));

        public bool IsGrabbing
        {
            get { return (bool)GetValue(IsGrabbingProperty); }
            set { SetValue(IsGrabbingProperty, value); }
        }

        public static readonly DependencyProperty IsBusyProperty =
            DependencyProperty.Register(nameof(IsBusy), typeof(bool), typeof(ImageDisplayView),
                new PropertyMetadata(false));

        public bool IsBusy
        {
            get => (bool)GetValue(IsBusyProperty);
            set => SetValue(IsBusyProperty, value);
        }

        public static readonly DependencyProperty IsDrawingRoiProperty =
            DependencyProperty.Register(nameof(IsDrawingRoi), typeof(bool), typeof(ImageDisplayView),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsDrawingRoiChanged));

        private static void OnIsDrawingRoiChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            // 当外部设置IsDrawingRoi为false时，可能需要取消内部绘制状态
            if (d is ImageDisplayView view && e.NewValue is bool newValue && !newValue)
            {
                view._isDrawingRoiInternal = false;
            }
        }

        public bool IsDrawingRoi
        {
            get => (bool)GetValue(IsDrawingRoiProperty);
            set => SetValue(IsDrawingRoiProperty, value);
        }

        public static readonly DependencyProperty StatusTextProperty =
            DependencyProperty.Register(nameof(StatusText), typeof(string), typeof(ImageDisplayView),
                new PropertyMetadata("未连接"));

        public string StatusText
        {
            get => (string)GetValue(StatusTextProperty);
            set => SetValue(StatusTextProperty, value);
        }

        /// <summary>
        /// 当前选择的相机
        /// </summary>
        public static readonly DependencyProperty SelectCameraProperty =
            DependencyProperty.Register(
            nameof(SelectCamera),
            typeof(ICamera),
            typeof(ImageDisplayView),
            new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public ICamera SelectCamera
        {
            get { return (ICamera)GetValue(SelectCameraProperty); }
            set { SetValue(SelectCameraProperty, value); }
        }

        #endregion

        #region 依赖属性 - 图像信息




        public static readonly DependencyProperty CrossCenterDataProperty =
            DependencyProperty.Register(
                nameof(CrossCenterData),
                typeof(RowColumn),
                typeof(ImageDisplayView),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnCrossCenterDataChanged));


        public RowColumn CrossCenterData
        {
            get { return (RowColumn)GetValue(CrossCenterDataProperty); }
            set { SetValue(CrossCenterDataProperty, value); }
        }


        public static readonly DependencyProperty FrameCountProperty =
            DependencyProperty.Register(nameof(FrameCount), typeof(ulong), typeof(ImageDisplayView),
                new PropertyMetadata(0UL));

        public ulong FrameCount
        {
            get => (ulong)GetValue(FrameCountProperty);
            set => SetValue(FrameCountProperty, value);
        }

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

        public static readonly DependencyProperty NoImageHintTextProperty =
            DependencyProperty.Register(nameof(NoImageHintText), typeof(string), typeof(ImageDisplayView),
                new PropertyMetadata("暂无图像"));

        public string NoImageHintText
        {
            get => (string)GetValue(NoImageHintTextProperty);
            set => SetValue(NoImageHintTextProperty, value);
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

        public static readonly DependencyProperty ShowNoImageHintProperty =
            DependencyProperty.Register(nameof(ShowNoImageHint), typeof(bool), typeof(ImageDisplayView),
                new PropertyMetadata(false));

        public bool ShowNoImageHint
        {
            get => (bool)GetValue(ShowNoImageHintProperty);
            set => SetValue(ShowNoImageHintProperty, value);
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



        public static readonly DependencyProperty IsCalibratingProperty =
            DependencyProperty.Register(
                nameof(IsCalibrating),
                typeof(bool),
                typeof(ImageDisplayView),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>
        /// 是否正在标定
        /// </summary>
        public bool IsCalibrating
        {
            get { return (bool)GetValue(IsCalibratingProperty); }
            set { SetValue(IsCalibratingProperty, value); }
        }

        #endregion

        #region 依赖属性 - 外观

        public static readonly DependencyProperty CardMarginProperty =
            DependencyProperty.Register(nameof(CardMargin), typeof(Thickness), typeof(ImageDisplayView),
                new PropertyMetadata(new Thickness(0)));

        public Thickness CardMargin
        {
            get => (Thickness)GetValue(CardMarginProperty);
            set => SetValue(CardMarginProperty, value);
        }

        public static readonly DependencyProperty StatusBarMarginProperty =
            DependencyProperty.Register(nameof(StatusBarMargin), typeof(Thickness), typeof(ImageDisplayView),
                new PropertyMetadata(new Thickness(0, 4, 0, 0)));

        public Thickness StatusBarMargin
        {
            get => (Thickness)GetValue(StatusBarMarginProperty);
            set => SetValue(StatusBarMarginProperty, value);
        }

        public static readonly DependencyProperty CardEffectProperty =
            DependencyProperty.Register(nameof(CardEffect), typeof(Effect), typeof(ImageDisplayView),
                new PropertyMetadata(null));

        public Effect? CardEffect
        {
            get => (Effect?)GetValue(CardEffectProperty);
            set => SetValue(CardEffectProperty, value);
        }

        #endregion

        #region 依赖属性 - ROI相关

        public static readonly DependencyProperty RoiListProperty =
            DependencyProperty.Register(
                nameof(RoiList),
                typeof(ObservableCollection<RoiItem>),
                typeof(ImageDisplayView),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnRoiListChanged));

        private static void OnRoiListChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ImageDisplayView view)
            {
                // ROI列表变更时刷新显示
                view.RenderFrame(useFlush: true);
            }
        }

        public ObservableCollection<RoiItem>? RoiList
        {
            get => (ObservableCollection<RoiItem>?)GetValue(RoiListProperty);
            set => SetValue(RoiListProperty, value);
        }

        #endregion

        #region 路由事件

        public static readonly RoutedEvent WindowInitializedEvent =
            EventManager.RegisterRoutedEvent(nameof(WindowInitialized), RoutingStrategy.Bubble,
                typeof(RoutedEventHandler), typeof(ImageDisplayView));

        public event RoutedEventHandler WindowInitialized
        {
            add => AddHandler(WindowInitializedEvent, value);
            remove => RemoveHandler(WindowInitializedEvent, value);
        }

        public static readonly RoutedEvent RoiDrawCompletedEvent =
            EventManager.RegisterRoutedEvent(nameof(RoiDrawCompleted), RoutingStrategy.Bubble,
                typeof(RoutedEventHandler), typeof(ImageDisplayView));

        public event RoutedEventHandler RoiDrawCompleted
        {
            add => AddHandler(RoiDrawCompletedEvent, value);
            remove => RemoveHandler(RoiDrawCompletedEvent, value);
        }

        public static readonly RoutedEvent RoiDrawCancelledEvent =
            EventManager.RegisterRoutedEvent(nameof(RoiDrawCancelled), RoutingStrategy.Bubble,
                typeof(RoutedEventHandler), typeof(ImageDisplayView));

        public event RoutedEventHandler RoiDrawCancelled
        {
            add => AddHandler(RoiDrawCancelledEvent, value);
            remove => RemoveHandler(RoiDrawCancelledEvent, value);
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

        #region 消息注册

        /// <summary>
        /// 注册所有消息处理器
        /// </summary>
        private void RegisterMessages()
        {
            if (_isMessagesRegistered) return;

            // 自适应窗口消息
            WeakReferenceMessenger.Default.Register<string, string>(
                this,                                                                   // 谁在听：我(ImageDisplayView)
                Commons.TOKEN_IMAGE_FIT_WINDOW,        // 听哪个频道
                (recipient, message) =>                                    // 收到消息后做什么
                {
                    Dispatcher.Invoke(() => FitToWindow());
                });

            // 1:1缩放消息
            WeakReferenceMessenger.Default.Register<object, string>(
                this,
                Commons.TOKEN_IMAGE_ZOOM_1TO1,
                (recipient, message) =>
                {
                    Dispatcher.Invoke(() => Zoom1To1());
                });

            // ==================== 新增：十字线消息 ====================
            WeakReferenceMessenger.Default.Register<object, string>(
                this,
                Commons.TOKEN_IMAGE_CROSSHAIR,
                (recipient, isEnabled) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        ShowCrosshair = (bool)isEnabled;
                        LogService.Instance.Info($"收到十字线消息: {isEnabled}", LogSource);
                    });
                });

            // ==================== 新增：网格线消息 ====================
            WeakReferenceMessenger.Default.Register<object, string>(
                this,
                Commons.TOKEN_IMAGE_GRID,
                (recipient, isEnabled) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        ShowGrid = (bool)isEnabled;
                        LogService.Instance.Info($"收到网格线消息: {isEnabled}", LogSource);
                    });
                });

            ToCreateEventHandler += ToHandleDrawRoiRequest;
            // ROI绘制请求消息
            WeakReferenceMessenger.Default.Register<DrawRoiRequestMessage, string>(
                this,
                Commons.TOKEN_DRAW_ROI_REQUEST,
                (recipient, message) =>
                {
                    Dispatcher.Invoke(() => HandleDrawRoiRequest(message.Value));
                });

            // 取消ROI绘制消息
            WeakReferenceMessenger.Default.Register<object, string>(
                this,
                Commons.TOKEN_CANCEL_ROI_DRAWING,
                (recipient, message) =>
                {
                    Dispatcher.Invoke(() => CancelDrawRoiInternal());
                });

            // 刷新ROI显示消息
            WeakReferenceMessenger.Default.Register<RefreshRoiDisplayMessage, string>(
                this,
                Commons.TOKEN_REFRESH_ROI_DISPLAY,
                (recipient, message) =>
                {
                    Dispatcher.Invoke(() => RenderFrame(useFlush: true));
                });

            WeakReferenceMessenger.Default.Register<ShowCaliRoiMessage, string>(
                this,
                Commons.TOKEN_CALI_ROI,
                (data, message) =>
                {
                    Dispatcher.Invoke(() => ShowCaliRoi(message.Value));
                });

            _isMessagesRegistered = true;
            LogService.Instance.Debug("ImageDisplayView 消息已注册", LogSource);
        }

        private void ShowCaliRoi(CaliData caliData)
        {

            // 添加窗口句柄检查
            if (HWindow == null || HWindow.Handle == IntPtr.Zero)
            {
                LogService.Instance.Error("Halcon窗口句柄无效或未初始化", LogSource);
                return;
            }

            //if (caliData.Image == null || caliData.ContoursAffineTrans == null)
            //{
            //    LogService.Instance.Warn("图像或轮廓数据为空", LogSource);
            //    return;
            //}


            HTuple hv_Width, hv_Height;

            try
            {

                if (caliData.Image != null && caliData.Image.IsInitialized())
                {
                    HWindow.DispObj(caliData.Image);
                }

                // 设置轮廓颜色和线宽
                HOperatorSet.SetColor(HWindow, caliData.Color);
                HOperatorSet.SetLineWidth(HWindow, 2);
                HObject hObject = caliData.ContoursAffineTrans;

                if (caliData.ContoursAffineTrans != null && caliData.ContoursAffineTrans.IsInitialized())
                {
                    // 显示轮廓
                    HWindow.DispObj(caliData.ContoursAffineTrans);
                }


            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"报错{ex}", LogSource);
                return;
            }
            finally
            {
            }
        }

        /// <summary>
        /// 取消消息注册
        /// </summary>
        private void UnregisterMessages()
        {
            if (!_isMessagesRegistered) return;

            WeakReferenceMessenger.Default.UnregisterAll(this);
            _isMessagesRegistered = false;
            LogService.Instance.Debug("ImageDisplayView 消息已取消注册", LogSource);
        }

        #endregion

        #region 属性变化回调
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
        /// 十字中心显示
        /// </summary>
        /// <param name="d"></param>
        /// <param name="e"></param>
        /// <exception cref="NotImplementedException"></exception>
        private static void OnCrossCenterDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            HObject crossCenter = null;
            try
            {
                if (d is ImageDisplayView view && e.NewValue != null && e.NewValue is RowColumn centerData)
                {
                    if (centerData.Row == 0 || centerData.Column == 0) return;

                    HOperatorSet.GenCrossContourXld(out crossCenter, centerData.Row, centerData.Column, 6, 0.785398);

                    string text = $"({centerData.Row}, {centerData.Column})";
                    // 参数必须是 HTuple 类型
                    HTuple genParamName = new HTuple("box");
                    HTuple genParamValue = new HTuple("false");

                    view.HWindow?.DispText(
                        text,                           // string 或 HTuple
                        "image",                        // 坐标系
                        centerData.Row,            // Row
                        centerData.Column + 25,         // Column  
                        "green",                        // 颜色
                        genParamName,                   // HTuple
                        genParamValue                   // HTuple
                    );

                    view.HWindow?.DispObj(crossCenter);
                    genParamName.Dispose();
                    genParamValue.Dispose();
                }
            }
            catch (Exception)
            {
                crossCenter?.Dispose();
            }
            finally
            {

                crossCenter?.Dispose();
            }

        }
        #endregion

        #region ROI绘制请求处理

        private void ToHandleDrawRoiRequest(RoiDrawRequest request)
        {
            Dispatcher.Invoke(() => HandleDrawRoiRequest(request));
        }
        /// <summary>
        /// 处理ROI绘制请求
        /// </summary>
        private void HandleDrawRoiRequest(RoiDrawRequest request)
        {
            if (request == null)
            {
                LogService.Instance.Warn("收到空的ROI绘制请求", LogSource);
                return;
            }

            LogService.Instance.Info($"收到ROI绘制请求: {request.RoiType}, RequestId: {request.RequestId}", LogSource);

            // 检查前置条件
            if (!_isHwindowInit)
            {
                LogService.Instance.Warn("Halcon窗口未初始化，无法绘制ROI", LogSource);
                SendDrawCompletedMessage(request.RequestId, request.SourceId, false, null, "Halcon窗口未初始化");
                return;
            }

            if (_currentDisplayImage == null)
            {
                LogService.Instance.Warn("没有图像，无法绘制ROI", LogSource);
                SendDrawCompletedMessage(request.RequestId, request.SourceId, false, null, "没有可用的图像");
                return;
            }

            if (_isDrawingRoiInternal)
            {
                LogService.Instance.Warn("已在绘制中，忽略新的绘制请求", LogSource);
                SendDrawCompletedMessage(request.RequestId, request.SourceId, false, null, "正在绘制中");
                return;
            }

            // 开始绘制
            StartDrawRoiInternal(request);
        }

        /// <summary>
        /// 内部开始绘制ROI
        /// </summary>
        private void StartDrawRoiInternal(RoiDrawRequest request)
        {
            // 标记正在绘制
            _isDrawingRoiInternal = true;
            _currentRoiType = request.RoiType;
            _currentDrawColor = request.Color ?? "green";
            _currentRequestId = request.RequestId;
            currentRequestSource = request.SourceId;
            IsDrawingRoi = true;

            // 更新绘制提示文本
            UpdateDrawingHintText(request.RoiType);

            // 鼠标变成十字准星
            Mouse.OverrideCursor = Cursors.Cross;

            // 在后台线程执行绘制（Halcon的Draw方法是阻塞的）
            Task.Run(() =>
            {
                RoiItem? roiItem = null;  // 绘制结果
                string? errorMessage = null;  // 错误信息

                try
                {
                    roiItem = ExecuteDrawRoi(request.RoiType);
                }
                catch (HOperatorException hex)
                {
                    // 用户取消绘制（按ESC或右键）
                    LogService.Instance.Debug($"ROI绘制被用户取消: {hex.Message}", LogSource);
                    errorMessage = "用户取消绘制";
                }
                catch (Exception ex)
                {
                    LogService.Instance.Error($"绘制ROI异常: {ex.Message}", LogSource);
                    errorMessage = ex.Message;
                }

                // 回到UI线程处理结果
                Dispatcher.Invoke(() =>
                {
                    FinishDrawing(roiItem, errorMessage);
                });
            });
        }

        /// <summary>
        /// 完成绘制处理
        /// </summary>
        private void FinishDrawing(RoiItem? roiItem, string? errorMessage)
        {
            // 重置状态
            _isDrawingRoiInternal = false;
            _currentRoiType = RoiType.None;
            IsDrawingRoi = false;
            Mouse.OverrideCursor = null;  // 鼠标恢复正常

            // 恢复flush模式
            if (HWindow != null)
            {
                try { HWindow.SetWindowParam("flush", "true"); } catch { }
            }

            // 发送完成消息
            bool success = roiItem != null && string.IsNullOrEmpty(errorMessage);

            //发送完成消息给 ViewModel
            SendDrawCompletedMessage(_currentRequestId, currentRequestSource, success, roiItem, errorMessage);

            // 触发路由事件
            if (success)
            {
                LastRoiTtem = roiItem;
                RaiseEvent(new RoutedEventArgs(RoiDrawCompletedEvent, this));
            }
            else
            {
                LastRoiTtem = null;
                RaiseEvent(new RoutedEventArgs(RoiDrawCancelledEvent, this));
            }

            // 刷新显示
            RenderFrame(useFlush: true);
        }

        /// <summary>
        /// 发送绘制完成信息
        /// </summary>
        /// <param name="requestId">绘制ID</param>
        /// <param name="requesSoures">发起绘制来源</param>
        /// <param name="success">是否成功</param>
        /// <param name="roiItem">ROI数据</param>
        /// <param name="errorMessage">失败信息</param>
        private void SendDrawCompletedMessage(Guid requestId, string requesSoures, bool success, RoiItem? roiItem, string? errorMessage)
        {
            var result = new RoiDrawResult
            {
                RequestId = requestId,
                Success = success,
                SourceId = requesSoures,
                RoiItem = roiItem,
                ErrorMessage = errorMessage
            };

            WeakReferenceMessenger.Default.Send(
                new RoiDrawCompletedMessage(result),
                Commons.TOKEN_DRAW_ROI_COMPLETED);

            LogService.Instance.Debug($"已发送ROI绘制完成消息: Success={success}, RequestId={requestId}", LogSource);
        }

        /// <summary>
        /// 更新绘制提示文本
        /// </summary>
        private void UpdateDrawingHintText(RoiType roiType)
        {
            DrawingHintText = roiType switch
            {
                RoiType.Rectangle => "绘制矩形：按住左键拖拽，释放完成",
                RoiType.RotatedRectangle => "绘制旋转矩形：点击设置中心，拖拽设置大小和角度",
                RoiType.Circle => "绘制圆形：点击设置圆心，拖拽设置半径",
                RoiType.Ellipse => "绘制椭圆：点击设置中心，拖拽设置大小和角度",
                RoiType.Polygon => "绘制多边形：点击添加顶点，右键完成",
                RoiType.FreeRegion => "绘制自由区域：按住左键绘制，右键完成",
                _ => "正在绘制ROI，右键完成/ESC取消"
            };
        }

        /// <summary>
        /// 内部取消绘制
        /// </summary>
        private void CancelDrawRoiInternal()
        {
            if (!_isDrawingRoiInternal) return;

            _isDrawingRoiInternal = false;
            _currentRoiType = RoiType.None;
            IsDrawingRoi = false;
            Mouse.OverrideCursor = null;

            if (HWindow != null)
            {
                try { HWindow.SetWindowParam("flush", "true"); } catch { }
            }

            RenderFrame(useFlush: true);
            LogService.Instance.Debug("ROI绘制已内部取消", LogSource);
        }

        #endregion

        #region 生命周期

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            InitializeHalconWindow();

            // 注册原有消息
            RegisterMessages();
            LogService.Instance.Debug("ImageDisplayView 已加载", LogSource);
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            UnregisterMessages();
            Cleanup();
            LogService.Instance.Debug("ImageDisplayView 已卸载", LogSource);
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            // 绘制期间不处理
            if (_isDrawingRoiInternal) return;

            // 更新缩放比例显示（内置功能会自动处理视图）
            if (_internalImageWidth > 0)
            {
                ZoomInfoText = $"{CurrentZoom * 100:F0}%";
            }
        }

        #endregion

        #region Halcon窗口初始化

        private void InitializeHalconWindow()
        {
            if (_isHwindowInit) return;

            try
            {
                if (HalconWindow?.HalconWindow == null)
                {
                    LogService.Instance.Debug("HalconWindow 控件为空", LogSource);
                    return;
                }
                // ✅ 启用内置的移动缩放
                HalconWindow.HMoveContent = true;
                HalconWindow.HZoomContent = HSmartWindowControlWPF.ZoomContent.WheelForwardZoomsIn;

                // ✅ 只挂接需要的事件（用于状态显示）
                HalconWindow.HMouseMove += OnHMouseMove;
                HalconWindow.HMouseWheel += OnHMouseWheel;

                var hWindow = HalconWindow.HalconWindow;
                hWindow.SetWindowParam("background_color", "gray");
                hWindow.SetColored(12);
                hWindow.SetLineWidth(1);
                hWindow.SetDraw("margin");
                hWindow.ClearWindow();

                _isHwindowInit = true;

                RaiseEvent(new RoutedEventArgs(WindowInitializedEvent, this));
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

            if (HalconWindow != null && _isHwindowInit)
            {
                try
                {
                    HalconWindow.HMouseMove -= OnHMouseMove;
                    HalconWindow.HMouseWheel -= OnHMouseWheel;
                }
                catch { }
            }
            _isHwindowInit = false;
        }

        #endregion

        #region 鼠标事件处理

        private void OnHMouseMove(object sender, HSmartWindowControlWPF.HMouseEventArgsWPF e)
        {
            // 绘制期间不处理
            if (_isDrawingRoiInternal) return;

            UpdateMousePositionDisplay(e.Column, e.Row);
        }

        private void OnHMouseWheel(object sender, HSmartWindowControlWPF.HMouseEventArgsWPF e)
        {
            // 绘制期间不处理
            if (_isDrawingRoiInternal) return;

            // 延迟更新，等内置缩放完成
            Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                ZoomInfoText = $"{CurrentZoom * 100:F0}%";
            });
        }

        private void UpdateMousePositionDisplay(double col, double row)
        {
            bool inRange = col >= 0 && row >= 0 && col < _internalImageWidth && row < _internalImageHeight;

            if (inRange && _currentDisplayImage != null)
            {
                if (System.Threading.Monitor.TryEnter(_displayLock, 0))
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
                        System.Threading.Monitor.Exit(_displayLock);
                    }
                }
            }
            else
            {
                MouseInfoText = $"X: {col:F0}  Y: {row:F0}  Gray: -";
            }
        }

        #endregion

        #region 渲染逻辑

        /// <summary>
        /// 渲染一帧
        /// </summary>
        /// <param name="useFlush">true=立即显示，false=手动控制flush时机</param>
        private void RenderFrame(bool useFlush = true)
        {
            if (HWindow == null) return;

            lock (_displayLock)
            {
                try
                {
                    // 设置flush模式
                    HWindow.SetWindowParam("flush", useFlush ? "true" : "false");

                    HWindow.ClearWindow();

                    if (_currentDisplayImage != null)
                    {
                        HWindow.DispObj(_currentDisplayImage);
                    }

                    if (!IsCalibrating)
                    {
                        RenderVisibleRois();
                    }

                    // ==================== 新增：渲染十字线和网格线 ====================
                    // 3. 渲染网格线（在十字线下面）
                    if (showGrid)
                    {
                        RenderGridLines();
                    }

                    // 4. 渲染十字线（在最上面）
                    if (showCrosshair)
                    {
                        RenderCrosshair();
                    }

                    if (!useFlush)
                    {
                        HWindow.FlushBuffer();
                    }

                    ZoomInfoText = $"{CurrentZoom * 100:F0}%";
                }
                catch (Exception ex)
                {
                    LogService.Instance.Debug($"渲染失败: {ex.Message}", LogSource);
                }
            }
        }

        /// <summary>
        /// 渲染所有可见的ROI
        /// </summary>
        private void RenderVisibleRois()
        {
            if (RoiList == null || HWindow == null) return;

            foreach (var roi in RoiList)
            {
                if (!roi.IsVisible || roi.Region == null) continue;

                try
                {
                    string color = roi.Color ?? "green";
                    int lineWidth = roi.IsSelected ? 3 : roi.LineWidth;

                    HWindow.SetColor(color);
                    HWindow.SetLineWidth(lineWidth);
                    HWindow.SetDraw("margin");
                    HWindow.DispObj(roi.Region);

                    if (roi.IsSelected)
                    {
                        DisplayRoiLabel(roi);
                    }
                }
                catch (Exception ex)
                {
                    LogService.Instance.Debug($"渲染ROI {roi.Name} 失败: {ex.Message}", LogSource);
                }
            }
        }

        private void DisplayRoiLabel(RoiItem roi)
        {
            if (HWindow == null) return;
            try
            {
                HWindow.SetColor("red");
                double labelRow = roi.CenterRow - 20;
                if (labelRow <= 0) labelRow = roi.CenterRow + 20;
                HWindow.SetTposition((int)labelRow, (int)roi.CenterCol);
                HWindow.WriteString(roi.Name);
            }
            catch { }
        }

        /// <summary>
        /// 渲染十字线
        /// </summary>
        private void RenderCrosshair()
        {
            if (HWindow == null || _internalImageWidth <= 0 || _internalImageHeight <= 0) return;

            try
            {
                // 计算图像中心点
                double centerRow = _internalImageHeight / 2;
                double centerCol = _internalImageWidth / 2;

                // 设置十字线样式
                HWindow.SetColor(crosshairColor);
                HWindow.SetLineWidth(1);
                HWindow.SetLineStyle(new HTuple()); // 实线

                // 绘制水平线（横跨整个图像）
                HWindow.DispLine(centerRow, 0, centerRow, _internalImageWidth - 1);

                // 绘制垂直线（横跨整个图像）
                HWindow.DispLine(0, centerCol, _internalImageHeight - 1, centerCol);

                // 可选：在中心点绘制小十字标记（更清晰）
                double crossSize = Math.Min(_internalImageWidth, _internalImageHeight) * 0.02; // 2%的图像尺寸
                HWindow.SetLineWidth(2);
                HWindow.DispLine(centerRow - crossSize, centerCol, centerRow + crossSize, centerCol);
                HWindow.DispLine(centerRow, centerCol - crossSize, centerRow, centerCol + crossSize);

                // 恢复默认线宽
                HWindow.SetLineWidth(1);
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染十字线失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 渲染网格线
        /// </summary>
        private void RenderGridLines()
        {
            if (HWindow == null || _internalImageWidth <= 0 || _internalImageHeight <= 0) return;

            try
            {
                // 设置网格线样式
                HWindow.SetColor(gridColor);
                HWindow.SetLineWidth(1);
                // 设置虚线样式 [线段长度, 间隔长度]
                HWindow.SetLineStyle(new HTuple(new int[] { 5, 5 }));

                int rows = Math.Max(1, gridRows);
                int cols = Math.Max(1, gridCols);

                double rowStep = _internalImageHeight / (rows + 1);
                double colStep = _internalImageWidth / (cols + 1);

                // 绘制水平网格线
                for (int i = 1; i <= rows; i++)
                {
                    double row = i * rowStep;
                    HWindow.DispLine(row, 0, row, _internalImageWidth - 1);
                }

                // 绘制垂直网格线
                for (int j = 1; j <= cols; j++)
                {
                    double col = j * colStep;
                    HWindow.DispLine(0, col, _internalImageHeight - 1, col);
                }

                // 恢复实线样式
                HWindow.SetLineStyle(new HTuple());
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"渲染网格线失败: {ex.Message}", LogSource);
            }
        }
        #endregion

        #region 公共方法 - 十字线和网格线控制

        /// <summary>
        /// 切换十字线显示
        /// </summary>
        public void ToggleCrosshair()
        {
            ShowCrosshair = !ShowCrosshair;
        }

        /// <summary>
        /// 切换网格线显示
        /// </summary>
        public void ToggleGrid()
        {
            ShowGrid = !ShowGrid;
        }

        /// <summary>
        /// 设置十字线颜色
        /// </summary>
        public void SetCrosshairColor(string color)
        {
            CrosshairColor = color;
        }

        /// <summary>
        /// 设置网格线颜色
        /// </summary>
        public void SetGridColor(string color)
        {
            GridColor = color;
        }

        /// <summary>
        /// 设置网格配置
        /// </summary>
        public void SetGridConfig(int rows, int cols)
        {
            GridRows = rows;
            GridCols = cols;
        }

        #endregion

        #region 公共方法 - 图像显示

        /// <summary>
        /// 显示图像（相机实时预览时调用）
        /// </summary>
        public void DisplayImage(HObject image)
        {
            if (image == null || !_isHwindowInit) return;
            if (_isDrawingRoiInternal) return;

            lock (_displayLock)
            {
                // 复制图像到内部引用
                _currentDisplayImage?.Dispose();
                _currentDisplayImage = image.CopyObj(1, -1);

                try
                {
                    HOperatorSet.GetImageSize(image, out HTuple w, out HTuple h);
                    _internalImageWidth = w.D;
                    _internalImageHeight = h.D;

                    if (_isFirstImage)
                    {
                        _isFirstImage = false;
                        FitToWindowInternal();
                        return;
                    }

                    //HWindow?.DispObj(image);
                }
                catch { }
                // 实时预览模式：立即显示
                RenderFrame();
            }

        }

        /// <summary>
        /// 设置图像（兼容接口）
        /// </summary>
        public void SetImage(HObject? image)
        {
            if (image != null)
                DisplayImage(image);
        }

        /// <summary>
        /// 自适应窗口
        /// </summary>
        public void FitToWindow()
        {
            FitToWindowInternal();
            RenderFrame(useFlush: true);
        }

        private void FitToWindowInternal()
        {
            if (_isDrawingRoiInternal) return;
            if (HWindow == null || _internalImageWidth <= 0 || _internalImageHeight <= 0) return;

            try
            {
                // 直接设置显示整个图像
                HWindow.SetPart(0, 0, _internalImageHeight - 1, _internalImageWidth - 1);

                // 刷新ROI显示
                RenderFrame();
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"适应窗口失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 1:1显示
        /// </summary>
        public void Zoom1To1()
        {
            if (_isDrawingRoiInternal) return;
            if (HWindow == null || _internalImageWidth <= 0 || _internalImageHeight <= 0) return;

            try
            {
                double windowWidth = HalconWindow.ActualWidth > 0 ? HalconWindow.ActualWidth : 640;
                double windowHeight = HalconWindow.ActualHeight > 0 ? HalconWindow.ActualHeight : 480;

                // 以图像中心为基准，按1:1比例显示
                double centerRow = _internalImageHeight / 2;
                double centerCol = _internalImageWidth / 2;

                double row1 = centerRow - windowHeight / 2;
                double col1 = centerCol - windowWidth / 2;
                double row2 = centerRow + windowHeight / 2;
                double col2 = centerCol + windowWidth / 2;

                HWindow.SetPart(row1, col1, row2, col2);

                RenderFrame();
            }
            catch (Exception ex)
            {
                LogService.Instance.Debug($"1:1显示失败: {ex.Message}", LogSource);
            }
        }

        /// <summary>
        /// 刷新显示
        /// </summary>
        public void RefreshDisplay()
        {
            RenderFrame(useFlush: true);
        }

        /// <summary>
        /// 清除窗口
        /// </summary>
        public void ClearWindow()
        {
            if (HWindow == null) return;
            try
            {
                HWindow.SetWindowParam("flush", "true");
                HWindow.ClearWindow();
                HWindow.SetPart(0, 0, -1, -1);
            }
            catch { }
        }

        /// <summary>
        /// 处理 FrameData 变化
        /// </summary>
        private async void HandleFrameDataChangedAsync(FrameData? oldFrame, FrameData? newFrame)
        {
            if (newFrame == null || !newFrame.IsValid || !_isHwindowInit)
                return;

            try
            {
                // 在后台线程转换图像
                HObject? hImage = await Task.Run(() =>
                {
                    try
                    {
                        return newFrame.ToHObject();
                    }
                    catch (Exception ex)
                    {
                        LogService.Instance.Error($"转换图像失败: {ex.Message}", LogSource);
                        return null;
                    }
                });

                if (hImage == null) return;

                // 回到UI线程显示
                await Dispatcher.InvokeAsync(() =>
                {
                    try
                    {
                        DisplayImage(hImage);
                        FrameCount = newFrame.FrameId;
                        ShowNoImageHint = false;
                    }
                    finally
                    {
                        hImage.Dispose();
                    }
                });
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"异步显示图像失败: {ex.Message}", LogSource);
            }
        }

        #endregion

        #region 公共方法 - 图像保存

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

        #region ROI绘制执行

        /// <summary>
        /// 执行绘制ROI
        /// </summary>
        private RoiItem? ExecuteDrawRoi(RoiType roiType)
        {
            if (HWindow == null) return null;

            // 绘制前先渲染当前状态
            Dispatcher.Invoke(() =>
            {
                lock (_displayLock)
                {
                    try
                    {
                        HWindow.SetWindowParam("flush", "false");
                        HWindow.ClearWindow();
                        if (_currentDisplayImage != null)
                            HWindow.DispObj(_currentDisplayImage);
                        RenderVisibleRois();
                        HWindow.FlushBuffer();
                    }
                    catch { }
                }
            });

            // 绘制时使用true模式以便看到交互效果
            HWindow.SetWindowParam("flush", "true");
            HWindow.SetColored(12);
            HWindow.SetLineWidth(2);
            HWindow.SetDraw("margin");

            try
            {
                return roiType switch
                {
                    RoiType.Rectangle => DrawRectangleRoi(),
                    RoiType.RotatedRectangle => DrawRotatedRectangleRoi(),
                    RoiType.Circle => DrawCircleRoi(),
                    RoiType.Ellipse => DrawEllipseRoi(),
                    RoiType.Polygon => DrawPolygonRoi(),
                    RoiType.FreeRegion => DrawFreeRegionRoi(),
                    _ => null
                };
            }
            finally
            {
                try { HWindow.SetWindowParam("flush", "true"); } catch { }
            }
        }

        private RoiItem DrawRectangleRoi()
        {
            // 1. 绘制矩形，获取对角点（row1=行起始, col1=列起始, row2=行结束, col2=列结束）
            HWindow!.DrawRectangle1(out double row1, out double col1, out double row2, out double col2);

            // 2. 生成Halcon矩形区域（参数顺序不变）
            HOperatorSet.GenRectangle1(out HObject region, row1, col1, row2, col2);

            // 3. 转换为X/Y/Width/Height并赋值给RoiItem
            return new RoiItem
            {
                Roitype = RoiType.Rectangle,
                X = (int)col1,          // 列起始 → X坐标
                Y = (int)row1,          // 行起始 → Y坐标
                Width = (int)(col2 - col1),  // 宽度 = 列结束 - 列起始
                Height = (int)(row2 - row1), // 高度 = 行结束 - 行起始
                Region = region,
                Color = _currentDrawColor,
                IsVisible = true
            };
        }

        private RoiItem DrawRotatedRectangleRoi()
        {
            HWindow!.DrawRectangle2(out double row, out double col, out double phi, out double length1, out double length2);
            HOperatorSet.GenRectangle2(out HObject region, row, col, phi, length1, length2);
            return new RoiItem
            {
                Roitype = RoiType.RotatedRectangle,
                Row = row,
                Col = col,
                Phi = phi,
                Length1 = length1,
                Length2 = length2,
                Region = region,
                Color = _currentDrawColor,
                IsVisible = true
            };
        }

        private RoiItem DrawCircleRoi()
        {
            HWindow!.DrawCircle(out double row, out double col, out double radius);
            HOperatorSet.GenCircle(out HObject region, row, col, radius);
            return new RoiItem
            {
                Roitype = RoiType.Circle,
                Row = row,
                Col = col,
                Radius = radius,
                Region = region,
                Color = _currentDrawColor,
                IsVisible = true
            };
        }

        private RoiItem DrawEllipseRoi()
        {
            HWindow!.DrawEllipse(out double row, out double col, out double phi, out double radius1, out double radius2);
            HOperatorSet.GenEllipse(out HObject region, row, col, phi, radius1, radius2);
            return new RoiItem
            {
                Roitype = RoiType.Ellipse,
                Row = row,
                Col = col,
                Phi = phi,
                Radius1 = radius1,
                Radius2 = radius2,
                Region = region,
                Color = _currentDrawColor,
                IsVisible = true
            };
        }

        private RoiItem DrawPolygonRoi()
        {
            HXLDCont xldContour = HWindow!.DrawXld("true", "true", "true", "true");
            HOperatorSet.GetContourXld(xldContour, out HTuple rows, out HTuple cols);
            HOperatorSet.GenRegionContourXld(xldContour, out HObject region, "filled");
            xldContour.Dispose();
            return new RoiItem
            {
                Roitype = RoiType.Polygon,
                Rows = rows.ToDArr(),
                Cols = cols.ToDArr(),
                Region = region,
                Color = _currentDrawColor,
                IsVisible = true
            };
        }

        private RoiItem DrawFreeRegionRoi()
        {
            HRegion freeRegion = HWindow!.DrawRegion();
            return new RoiItem
            {
                Roitype = RoiType.FreeRegion,
                Region = freeRegion,
                Color = _currentDrawColor,
                IsVisible = true
            };
        }

        #endregion

        #region 公共方法 - ROI绘制（保留用于外部直接调用）

        /// <summary>
        /// 开始绘制ROI（外部调用接口，保留兼容性）
        /// </summary>
        public void StartDrawRoi(RoiType roiType, string color = "green")
        {
            var request = new RoiDrawRequest
            {
                RoiType = roiType,
                Color = color,
                RequestId = Guid.NewGuid()
            };
            HandleDrawRoiRequest(request);
        }

        /// <summary>
        /// 取消绘制ROI（外部调用接口）
        /// </summary>
        public void CancelDrawRoi()
        {
            CancelDrawRoiInternal();
        }

        #endregion

        #region 公共方法 - 辅助

        public Point GetMousePosition() => Mouse.GetPosition(HalconWindow);

        public Size GetHalconWindowSize() => new Size(
            HalconWindow?.ActualWidth ?? 0,
            HalconWindow?.ActualHeight ?? 0);

        public void UpdateMouseInfo(double x, double y, int grayValue)
        {
            MouseInfoText = $"X: {x:F0}  Y: {y:F0}  Gray: {grayValue}";
        }

        public void UpdateMouseInfo(string info) => MouseInfoText = info;

        public void UpdateZoomInfo(double zoomPercent)
        {
            ZoomInfoText = $"{zoomPercent:F0}%";
        }

        #endregion
    }
}