using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace JZNB.AOI.Controls.Views.Camera
{
    /// <summary>
    /// 图像操作模块 - 提供图像显示控制和文件操作功能
    /// </summary>
    public partial class ImageOperationView : UserControl, INotifyPropertyChanged
    {
        #region 私有字段

        private ICommand _defaultFitWindowCommand;
        private ICommand _defaultZoom1To1Command;
        private ICommand _defaultCrosshairCommand;
        private ICommand _defaultGridCommand;

        #endregion

        #region 依赖属性

        /// <summary>
        /// 自适应窗口命令
        /// </summary>
        public static readonly DependencyProperty FitWindowCommandProperty =
            DependencyProperty.Register(
                nameof(FitWindowCommand),
                typeof(ICommand),
                typeof(ImageOperationView),
                new PropertyMetadata(null, (d, e) =>
                    ((ImageOperationView)d).OnPropertyChanged(nameof(CheckFitWindowCommand))));

        public ICommand? FitWindowCommand
        {
            get => (ICommand?)GetValue(FitWindowCommandProperty);
            set => SetValue(FitWindowCommandProperty, value);
        }

        /// <summary>
        /// 1:1显示命令
        /// </summary>
        public static readonly DependencyProperty Zoom1To1CommandProperty =
            DependencyProperty.Register(
                nameof(Zoom1To1Command),
                typeof(ICommand),
                typeof(ImageOperationView),
                new PropertyMetadata(null, (d, e) =>
                    ((ImageOperationView)d).OnPropertyChanged(nameof(CheckZoom1To1Command))));

        public ICommand? Zoom1To1Command
        {
            get => (ICommand?)GetValue(Zoom1To1CommandProperty);
            set => SetValue(Zoom1To1CommandProperty, value);
        }

        /// <summary>
        /// 十字线命令
        /// </summary>
        public static readonly DependencyProperty CrosshairCommandProperty =
            DependencyProperty.Register(
                nameof(CrosshairCommand),
                typeof(ICommand),
                typeof(ImageOperationView),
                new PropertyMetadata(null, (d, e) =>
                    ((ImageOperationView)d).OnPropertyChanged(nameof(CheckCrosshairCommand))));

        public ICommand? CrosshairCommand
        {
            get => (ICommand?)GetValue(CrosshairCommandProperty);
            set => SetValue(CrosshairCommandProperty, value);
        }

        /// <summary>
        /// 网格线命令
        /// </summary>
        public static readonly DependencyProperty GridCommandProperty =
            DependencyProperty.Register(
                nameof(GridCommand),
                typeof(ICommand),
                typeof(ImageOperationView),
                new PropertyMetadata(null, (d, e) =>
                    ((ImageOperationView)d).OnPropertyChanged(nameof(CheckGridCommand))));

        public ICommand? GridCommand
        {
            get => (ICommand?)GetValue(GridCommandProperty);
            set => SetValue(GridCommandProperty, value);
        }

        /// <summary>
        /// 十字线是否启用
        /// </summary>
        public static readonly DependencyProperty IsCrosshairEnabledProperty =
            DependencyProperty.Register(
                nameof(IsCrosshairEnabled),
                typeof(bool),
                typeof(ImageOperationView),
                new FrameworkPropertyMetadata(false,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnCrosshairEnabledChanged));

        public bool IsCrosshairEnabled
        {
            get => (bool)GetValue(IsCrosshairEnabledProperty);
            set => SetValue(IsCrosshairEnabledProperty, value);
        }

        private static void OnCrosshairEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ImageOperationView)d;
            control.RaiseEvent(new RoutedEventArgs(CrosshairChangedEvent, control));
        }

        /// <summary>
        /// 网格线是否启用
        /// </summary>
        public static readonly DependencyProperty IsGridEnabledProperty =
            DependencyProperty.Register(
                nameof(IsGridEnabled),
                typeof(bool),
                typeof(ImageOperationView),
                new FrameworkPropertyMetadata(false,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnGridEnabledChanged));

        public bool IsGridEnabled
        {
            get => (bool)GetValue(IsGridEnabledProperty);
            set => SetValue(IsGridEnabledProperty, value);
        }


        public static readonly DependencyProperty IsRectangleVisibleProperty =
            DependencyProperty.Register(
                nameof(IsRectangleVisible),
                typeof(bool),
                typeof(ImageOperationView),
                new PropertyMetadata(true));

        /// <summary>
        /// 绘制矩形是否显示
        /// </summary>
        public bool IsRectangleVisible
        {
            get { return (bool)GetValue(IsRectangleVisibleProperty); }
            set { SetValue(IsRectangleVisibleProperty, value); }
        }



        public static readonly DependencyProperty IsRotatedRectangleVisibleProperty =
        DependencyProperty.Register(
            nameof(IsRotatedRectangleVisible),
            typeof(bool),
            typeof(ImageOperationView),
            new PropertyMetadata(true));

        /// <summary>
        /// 绘制旋转矩形是否显示
        /// </summary>
        public bool IsRotatedRectangleVisible
        {
            get { return (bool)GetValue(IsRotatedRectangleVisibleProperty); }
            set { SetValue(IsRotatedRectangleVisibleProperty, value); }
        }




        public static readonly DependencyProperty IsDrawCircleVisibleProperty =
        DependencyProperty.Register(
        nameof(IsDrawCircleVisible),
        typeof(bool),
        typeof(ImageOperationView),
        new PropertyMetadata(true));

        /// <summary>
        /// 绘圆形是否显示
        /// </summary>
        public bool IsDrawCircleVisible
        {
            get { return (bool)GetValue(IsDrawCircleVisibleProperty); }
            set { SetValue(IsDrawCircleVisibleProperty, value); }
        }

        
        public static readonly DependencyProperty IsDrawEllipseVisibleProperty =
        DependencyProperty.Register(
        nameof(IsDrawEllipseVisible),
        typeof(bool),
        typeof(ImageOperationView),
        new PropertyMetadata(true));

        /// <summary>
        /// 绘椭圆形是否显示
        /// </summary>
        public bool IsDrawEllipseVisible
        {
            get { return (bool)GetValue(IsDrawEllipseVisibleProperty); }
            set { SetValue(IsDrawEllipseVisibleProperty, value); }
        }



        
        public static readonly DependencyProperty IsDrawPolygonVisibleProperty =
        DependencyProperty.Register(
        nameof(IsDrawPolygonVisible),
        typeof(bool),
        typeof(ImageOperationView),
        new PropertyMetadata(true));

        /// <summary>
        /// 绘多边形是否显示
        /// </summary>
        public bool IsDrawPolygonVisible
        {
            get { return (bool)GetValue(IsDrawPolygonVisibleProperty); }
            set { SetValue(IsDrawPolygonVisibleProperty, value); }
        }


        public static readonly DependencyProperty IsDrawFreeRegionVisibleProperty =
        DependencyProperty.Register(
        nameof(IsDrawFreeRegionVisible),
        typeof(bool),
        typeof(ImageOperationView),
        new PropertyMetadata(true));

        /// <summary>
        /// 绘自定义形状按钮是否显示
        /// </summary>
        public bool IsDrawFreeRegionVisible
        {
            get { return (bool)GetValue(IsDrawFreeRegionVisibleProperty); }
            set { SetValue(IsDrawFreeRegionVisibleProperty, value); }
        }

        /// <summary>
        /// 保存图像命令
        /// </summary>
        public static readonly DependencyProperty SaveImageCommandProperty =
            DependencyProperty.Register(
                nameof(SaveImageCommand),
                typeof(ICommand),
                typeof(ImageOperationView),
                new PropertyMetadata(null));

        public ICommand? SaveImageCommand
        {
            get => (ICommand?)GetValue(SaveImageCommandProperty);
            set => SetValue(SaveImageCommandProperty, value);
        }

        /// <summary>
        /// 加载图像命令
        /// </summary>
        public static readonly DependencyProperty LoadImageCommandProperty =
            DependencyProperty.Register(
                nameof(LoadImageCommand),
                typeof(ICommand),
                typeof(ImageOperationView),
                new PropertyMetadata(null));

        public ICommand? LoadImageCommand
        {
            get => (ICommand?)GetValue(LoadImageCommandProperty);
            set => SetValue(LoadImageCommandProperty, value);
        }

        /// <summary>
        /// 是否显示保存按钮
        /// </summary>
        public static readonly DependencyProperty ShowSaveButtonProperty =
            DependencyProperty.Register(
                nameof(ShowSaveButton),
                typeof(bool),
                typeof(ImageOperationView),
                new PropertyMetadata(true));

        public bool ShowSaveButton
        {
            get => (bool)GetValue(ShowSaveButtonProperty);
            set => SetValue(ShowSaveButtonProperty, value);
        }

        /// <summary>
        /// 是否显示加载按钮
        /// </summary>
        public static readonly DependencyProperty ShowLoadButtonProperty =
            DependencyProperty.Register(
                nameof(ShowLoadButton),
                typeof(bool),
                typeof(ImageOperationView),
                new PropertyMetadata(true));

        public bool ShowLoadButton
        {
            get => (bool)GetValue(ShowLoadButtonProperty);
            set => SetValue(ShowLoadButtonProperty, value);
        }

        /// <summary>
        /// 是否显示十字线按钮
        /// </summary>
        public static readonly DependencyProperty ShowCrosshairButtonProperty =
            DependencyProperty.Register(
                nameof(ShowCrosshairButton),
                typeof(bool),
                typeof(ImageOperationView),
                new PropertyMetadata(true));

        public bool ShowCrosshairButton
        {
            get => (bool)GetValue(ShowCrosshairButtonProperty);
            set => SetValue(ShowCrosshairButtonProperty, value);
        }

        /// <summary>
        /// 是否显示网格线按钮
        /// </summary>
        public static readonly DependencyProperty ShowGridButtonProperty =
            DependencyProperty.Register(
                nameof(ShowGridButton),
                typeof(bool),
                typeof(ImageOperationView),
                new PropertyMetadata(true));

        public bool ShowGridButton
        {
            get => (bool)GetValue(ShowGridButtonProperty);
            set => SetValue(ShowGridButtonProperty, value);
        }

        #endregion

        #region 依赖属性 - 绘制命令
        /// <summary>
        /// 绘制矩形命令
        /// </summary>
        public static readonly DependencyProperty DrawRectangleCommandProperty =
            DependencyProperty.Register(
                nameof(DrawRectangleCommand),
                typeof(ICommand),
                typeof(ImageOperationView));

        public ICommand? DrawRectangleCommand
        {
            get => (ICommand?)GetValue(DrawRectangleCommandProperty);
            set => SetValue(DrawRectangleCommandProperty, value);
        }

        /// <summary>
        /// 绘制旋转矩形命令
        /// </summary>
        public static readonly DependencyProperty DrawRotatedRectangleCommandProperty =
            DependencyProperty.Register(nameof(DrawRotatedRectangleCommand), typeof(ICommand), typeof(ImageOperationView));

        public ICommand? DrawRotatedRectangleCommand
        {
            get => (ICommand?)GetValue(DrawRotatedRectangleCommandProperty);
            set => SetValue(DrawRotatedRectangleCommandProperty, value);
        }

        /// <summary>
        /// 绘制圆形命令
        /// </summary>
        public static readonly DependencyProperty DrawCircleCommandProperty =
            DependencyProperty.Register(nameof(DrawCircleCommand), typeof(ICommand), typeof(ImageOperationView));

        public ICommand? DrawCircleCommand
        {
            get => (ICommand?)GetValue(DrawCircleCommandProperty);
            set => SetValue(DrawCircleCommandProperty, value);
        }

        /// <summary>
        /// 绘制椭圆命令
        /// </summary>
        public static readonly DependencyProperty DrawEllipseCommandProperty =
            DependencyProperty.Register(nameof(DrawEllipseCommand), typeof(ICommand), typeof(ImageOperationView));

        public ICommand? DrawEllipseCommand
        {
            get => (ICommand?)GetValue(DrawEllipseCommandProperty);
            set => SetValue(DrawEllipseCommandProperty, value);
        }

        /// <summary>
        /// 绘制多边形命令
        /// </summary>
        public static readonly DependencyProperty DrawPolygonCommandProperty =
            DependencyProperty.Register(nameof(DrawPolygonCommand), typeof(ICommand), typeof(ImageOperationView));

        public ICommand? DrawPolygonCommand
        {
            get => (ICommand?)GetValue(DrawPolygonCommandProperty);
            set => SetValue(DrawPolygonCommandProperty, value);
        }

        /// <summary>
        /// 绘制自由区域命令
        /// </summary>
        public static readonly DependencyProperty DrawFreeRegionCommandProperty =
            DependencyProperty.Register(nameof(DrawFreeRegionCommand), typeof(ICommand), typeof(ImageOperationView));

        public ICommand? DrawFreeRegionCommand
        {
            get => (ICommand?)GetValue(DrawFreeRegionCommandProperty);
            set => SetValue(DrawFreeRegionCommandProperty, value);
        }

        #endregion

        #region 有效命令属性

        /// <summary>
        /// 有效的自适应窗口命令
        /// </summary>
        public ICommand CheckFitWindowCommand => FitWindowCommand ?? _defaultFitWindowCommand;

        /// <summary>
        /// 有效的1:1显示命令
        /// </summary>
        public ICommand CheckZoom1To1Command => Zoom1To1Command ?? _defaultZoom1To1Command;

        /// <summary>
        /// 有效的十字线命令
        /// </summary>
        public ICommand CheckCrosshairCommand => CrosshairCommand ?? _defaultCrosshairCommand;

        /// <summary>
        /// 有效的网格线命令
        /// </summary>
        public ICommand CheckGridCommand => GridCommand ?? _defaultGridCommand;

        #endregion

        #region 路由事件

        /// <summary>
        /// 自适应窗口点击事件
        /// </summary>
        public static readonly RoutedEvent FitWindowClickedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(FitWindowClicked),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(ImageOperationView));

        public event RoutedEventHandler FitWindowClicked
        {
            add => AddHandler(FitWindowClickedEvent, value);
            remove => RemoveHandler(FitWindowClickedEvent, value);
        }

        /// <summary>
        /// 1:1显示点击事件
        /// </summary>
        public static readonly RoutedEvent Zoom1To1ClickedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(Zoom1To1Clicked),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(ImageOperationView));

        public event RoutedEventHandler Zoom1To1Clicked
        {
            add => AddHandler(Zoom1To1ClickedEvent, value);
            remove => RemoveHandler(Zoom1To1ClickedEvent, value);
        }

        /// <summary>
        /// 十字线状态变化事件
        /// </summary>
        public static readonly RoutedEvent CrosshairChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(CrosshairChanged),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(ImageOperationView));

        public event RoutedEventHandler CrosshairChanged
        {
            add => AddHandler(CrosshairChangedEvent, value);
            remove => RemoveHandler(CrosshairChangedEvent, value);
        }

        /// <summary>
        /// 网格线状态变化事件
        /// </summary>
        public static readonly RoutedEvent GridChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(GridChanged),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(ImageOperationView));

        public event RoutedEventHandler GridChanged
        {
            add => AddHandler(GridChangedEvent, value);
            remove => RemoveHandler(GridChangedEvent, value);
        }

        #endregion

        #region 构造函数

        public ImageOperationView()
        {
            // 初始化默认命令
            _defaultFitWindowCommand = new RelayCommand(DefaultFitWindow);
            _defaultZoom1To1Command = new RelayCommand(DefaultZoom1To1);
            _defaultCrosshairCommand = new RelayCommand(DefaultCrosshair);
            _defaultGridCommand = new RelayCommand(DefaultGrid);

            InitializeComponent();
        }

        #endregion

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion

        #region 默认命令实现

        /// <summary>
        /// 默认自适应窗口命令
        /// </summary>
        private void DefaultFitWindow()
        {
            RaiseEvent(new RoutedEventArgs(FitWindowClickedEvent, this));
            WeakReferenceMessenger.Default.Send<string, string>("FitWindow", Commons.TOKEN_IMAGE_FIT_WINDOW);
        }

        /// <summary>
        /// 默认1:1显示命令
        /// </summary>
        private void DefaultZoom1To1()
        {
            RaiseEvent(new RoutedEventArgs(Zoom1To1ClickedEvent, this));
            WeakReferenceMessenger.Default.Send<object, string>(true, Commons.TOKEN_IMAGE_ZOOM_1TO1);
        }

        /// <summary>
        /// 默认十字线命令 - 切换十字线显示状态
        /// </summary>
        private void DefaultCrosshair()
        {

            // 发送消息（传递当前启用状态）
            WeakReferenceMessenger.Default.Send<object, string>(
                IsCrosshairEnabled,
                Commons.TOKEN_IMAGE_CROSSHAIR);
        }

        /// <summary>
        /// 默认网格线命令 - 切换网格线显示状态
        /// </summary>
        private void DefaultGrid()
        {
            // 发送消息（传递当前启用状态）
            WeakReferenceMessenger.Default.Send<object, string>(
                IsGridEnabled,
                Commons.TOKEN_IMAGE_GRID);
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 获取自适应窗口按钮
        /// </summary>
        public Button GetFitWindowButton() => BtnFitWindow;

        /// <summary>
        /// 获取1:1显示按钮
        /// </summary>
        public Button GetZoom1To1Button() => BtnZoom1To1;

        /// <summary>
        /// 获取十字线按钮
        /// </summary>
        public ToggleButton GetCrosshairButton() => BtnCrosshair;

        /// <summary>
        /// 获取网格线按钮
        /// </summary>
        public ToggleButton GetGridButton() => BtnGrid;

        private static void OnGridEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ImageOperationView)d;
            control.RaiseEvent(new RoutedEventArgs(GridChangedEvent, control));
        }

        #endregion
    }
}