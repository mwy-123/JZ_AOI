using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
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

        #endregion

        #region 有效命令属性

        /// <summary>
        /// 有效的自适应窗口命令 - 优先使用外部绑定的命令，否则使用默认命令
        /// </summary>
        public ICommand CheckFitWindowCommand => FitWindowCommand ?? _defaultFitWindowCommand;

        /// <summary>
        /// 有效的1:1显示命令 - 优先使用外部绑定的命令，否则使用默认命令
        /// </summary>
        public ICommand CheckZoom1To1Command => Zoom1To1Command ?? _defaultZoom1To1Command;

        #endregion

        #region 路由事件

        /// <summary>
        /// 自适应窗口点击事件（用于无命令绑定场景）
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
        /// 1:1显示点击事件（用于无命令绑定场景）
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

        #endregion

        #region 构造函数

        public ImageOperationView()
        {
            // 初始化默认命令
            _defaultFitWindowCommand = new RelayCommand(DefaultFitWindow);
            _defaultZoom1To1Command = new RelayCommand(DefaultZoom1To1);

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
        /// 默认自适应窗口命令 - 发送消息通知
        /// </summary>
        private void DefaultFitWindow()
        {
            // 触发路由事件
            RaiseEvent(new RoutedEventArgs(FitWindowClickedEvent, this));

            // 发送消息
            WeakReferenceMessenger.Default.Send<string, string>("FitWindow", Commons.TOKEN_IMAGE_FIT_WINDOW);
        }

        /// <summary>
        /// 默认1:1显示命令 - 发送消息通知
        /// </summary>
        private void DefaultZoom1To1()
        {
            // 触发路由事件
            RaiseEvent(new RoutedEventArgs(Zoom1To1ClickedEvent, this));

            // 发送消息
            WeakReferenceMessenger.Default.Send<object, string>(true, Commons.TOKEN_IMAGE_ZOOM_1TO1);
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 获取自适应窗口按钮（供外部直接操作）
        /// </summary>
        public Button GetFitWindowButton() => BtnFitWindow;

        /// <summary>
        /// 获取1:1显示按钮（供外部直接操作）
        /// </summary>
        public Button GetZoom1To1Button() => BtnZoom1To1;

        #endregion
    }
}