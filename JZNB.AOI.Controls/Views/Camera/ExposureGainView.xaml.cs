using JZNB.AOI.Globals.Camera.Adapter;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace JZNB.AOI.Controls.Views.Camera
{
    /// <summary>
    /// 曝光与增益模块 - 提供曝光时间和增益的设置功能
    /// </summary>
    public partial class ExposureGainView : UserControl
    {
        #region 依赖属性

        /// <summary>
        /// 选中的相机
        /// </summary>
        public static readonly DependencyProperty SelectedCameraProperty =
            DependencyProperty.Register(
                nameof(SelectedCamera),
                typeof(ICamera),
                typeof(ExposureGainView),
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public ICamera? SelectedCamera
        {
            get => (ICamera?)GetValue(SelectedCameraProperty);
            set => SetValue(SelectedCameraProperty, value);
        }

        /// <summary>
        /// 曝光时间
        /// </summary>
        public static readonly DependencyProperty ExposureTimeProperty =
            DependencyProperty.Register(
                nameof(ExposureTime),
                typeof(double),
                typeof(ExposureGainView),
                new FrameworkPropertyMetadata(
                    1000.0,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnExposureTimeChanged));

        public double ExposureTime
        {
            get => (double)GetValue(ExposureTimeProperty);
            set => SetValue(ExposureTimeProperty, value);
        }

        /// <summary>
        /// 增益
        /// </summary>
        public static readonly DependencyProperty GainProperty =
            DependencyProperty.Register(
                nameof(Gain),
                typeof(double),
                typeof(ExposureGainView),
                new FrameworkPropertyMetadata(
                    1.0,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnGainChanged));

        public double Gain
        {
            get => (double)GetValue(GainProperty);
            set => SetValue(GainProperty, value);
        }

        /// <summary>
        /// 应用曝光命令
        /// </summary>
        public static readonly DependencyProperty ApplyExposureCommandProperty =
            DependencyProperty.Register(
                nameof(ApplyExposureCommand),
                typeof(ICommand),
                typeof(ExposureGainView),
                new PropertyMetadata(null));

        public ICommand? ApplyExposureCommand
        {
            get => (ICommand?)GetValue(ApplyExposureCommandProperty);
            set => SetValue(ApplyExposureCommandProperty, value);
        }

        /// <summary>
        /// 应用增益命令
        /// </summary>
        public static readonly DependencyProperty ApplyGainCommandProperty =
            DependencyProperty.Register(
                nameof(ApplyGainCommand),
                typeof(ICommand),
                typeof(ExposureGainView),
                new PropertyMetadata(null));

        public ICommand? ApplyGainCommand
        {
            get => (ICommand?)GetValue(ApplyGainCommandProperty);
            set => SetValue(ApplyGainCommandProperty, value);
        }

        /// <summary>
        /// 是否可用
        /// </summary>
        public static readonly new DependencyProperty IsEnabledProperty =
            DependencyProperty.Register(
                nameof(IsEnabled),
                typeof(bool),
                typeof(ExposureGainView),
                new PropertyMetadata(true));

        public new bool IsEnabled
        {
            get => (bool)GetValue(IsEnabledProperty);
            set => SetValue(IsEnabledProperty, value);
        }

        /// <summary>
        /// 标题
        /// </summary>
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(
                nameof(Title),
                typeof(string),
                typeof(ExposureGainView),
                new PropertyMetadata("曝光与增益"));

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        /// <summary>
        /// 是否显示标题
        /// </summary>
        public static readonly DependencyProperty ShowTitleProperty =
            DependencyProperty.Register(
                nameof(ShowTitle),
                typeof(bool),
                typeof(ExposureGainView),
                new PropertyMetadata(true));

        public bool ShowTitle
        {
            get => (bool)GetValue(ShowTitleProperty);
            set => SetValue(ShowTitleProperty, value);
        }

        /// <summary>
        /// 曝光标签文字
        /// </summary>
        public static readonly DependencyProperty ExposureLabelProperty =
            DependencyProperty.Register(
                nameof(ExposureLabel),
                typeof(string),
                typeof(ExposureGainView),
                new PropertyMetadata("曝光(μs):"));

        public string ExposureLabel
        {
            get => (string)GetValue(ExposureLabelProperty);
            set => SetValue(ExposureLabelProperty, value);
        }

        /// <summary>
        /// 增益标签文字
        /// </summary>
        public static readonly DependencyProperty GainLabelProperty =
            DependencyProperty.Register(
                nameof(GainLabel),
                typeof(string),
                typeof(ExposureGainView),
                new PropertyMetadata("增益:"));

        public string GainLabel
        {
            get => (string)GetValue(GainLabelProperty);
            set => SetValue(GainLabelProperty, value);
        }

        /// <summary>
        /// 应用按钮文字
        /// </summary>
        public static readonly DependencyProperty ApplyButtonTextProperty =
            DependencyProperty.Register(
                nameof(ApplyButtonText),
                typeof(string),
                typeof(ExposureGainView),
                new PropertyMetadata("应用"));

        public string ApplyButtonText
        {
            get => (string)GetValue(ApplyButtonTextProperty);
            set => SetValue(ApplyButtonTextProperty, value);
        }

        /// <summary>
        /// 布局方向 (Vertical=垂直两行, Horizontal=水平一行)
        /// </summary>
        public static readonly DependencyProperty OrientationProperty =
            DependencyProperty.Register(
                nameof(Orientation),
                typeof(Orientation),
                typeof(ExposureGainView),
                new PropertyMetadata(Orientation.Vertical));

        /// <summary>
        /// 布局方向 (Vertical=垂直两行, Horizontal=水平一行)
        /// </summary>
        public Orientation Orientation
        {
            get => (Orientation)GetValue(OrientationProperty);
            set => SetValue(OrientationProperty, value);
        }

        /// <summary>
        /// TextBox宽度
        /// </summary>
        public static readonly DependencyProperty TextBoxWidthProperty =
            DependencyProperty.Register(
                nameof(TextBoxWidth),
                typeof(double),
                typeof(ExposureGainView),
                new PropertyMetadata(120.0));

        public double TextBoxWidth
        {
            get => (double)GetValue(TextBoxWidthProperty);
            set => SetValue(TextBoxWidthProperty, value);
        }

        /// <summary>
        /// 标签宽度
        /// </summary>
        public static readonly DependencyProperty LabelWidthProperty =
            DependencyProperty.Register(
                nameof(LabelWidth),
                typeof(double),
                typeof(ExposureGainView),
                new PropertyMetadata(70.0));

        public double LabelWidth
        {
            get => (double)GetValue(LabelWidthProperty);
            set => SetValue(LabelWidthProperty, value);
        }

        /// <summary>
        /// 是否显示应用按钮
        /// </summary>
        public static readonly DependencyProperty ShowApplyButtonProperty =
            DependencyProperty.Register(
                nameof(ShowApplyButton),
                typeof(bool),
                typeof(ExposureGainView),
                new PropertyMetadata(true));

        public bool ShowApplyButton
        {
            get => (bool)GetValue(ShowApplyButtonProperty);
            set => SetValue(ShowApplyButtonProperty, value);
        }

        /// <summary>
        /// 按钮宽度
        /// </summary>
        public static readonly DependencyProperty ButtonWidthProperty =
            DependencyProperty.Register(
                nameof(ButtonWidth),
                typeof(double),
                typeof(ExposureGainView),
                new PropertyMetadata(45.0));

        public double ButtonWidth
        {
            get => (double)GetValue(ButtonWidthProperty);
            set => SetValue(ButtonWidthProperty, value);
        }

        /// <summary>
        /// 项目间距
        /// </summary>
        public static readonly DependencyProperty ItemSpacingProperty =
            DependencyProperty.Register(
                nameof(ItemSpacing),
                typeof(double),
                typeof(ExposureGainView),
                new PropertyMetadata(8.0));

        public double ItemSpacing
        {
            get => (double)GetValue(ItemSpacingProperty);
            set => SetValue(ItemSpacingProperty, value);
        }

        #endregion

        #region 路由事件

        /// <summary>
        /// 曝光时间变更事件
        /// </summary>
        public static readonly RoutedEvent ExposureTimeChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(ExposureTimeChanged),
                RoutingStrategy.Bubble,
                typeof(RoutedPropertyChangedEventHandler<double>),
                typeof(ExposureGainView));

        public event RoutedPropertyChangedEventHandler<double> ExposureTimeChanged
        {
            add => AddHandler(ExposureTimeChangedEvent, value);
            remove => RemoveHandler(ExposureTimeChangedEvent, value);
        }

        /// <summary>
        /// 增益变更事件
        /// </summary>
        public static readonly RoutedEvent GainChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(GainChanged),
                RoutingStrategy.Bubble,
                typeof(RoutedPropertyChangedEventHandler<double>),
                typeof(ExposureGainView));

        public event RoutedPropertyChangedEventHandler<double> GainChanged
        {
            add => AddHandler(GainChangedEvent, value);
            remove => RemoveHandler(GainChangedEvent, value);
        }

        #endregion

        #region 构造函数

        public ExposureGainView()
        {
            InitializeComponent();
        }

        #endregion

        #region 依赖属性变更回调

        /// <summary>
        /// 曝光时间变更回调
        /// </summary>
        private static void OnExposureTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ExposureGainView control)
            {
                var args = new RoutedPropertyChangedEventArgs<double>(
                    (double)e.OldValue,
                    (double)e.NewValue,
                    ExposureTimeChangedEvent);
                control.RaiseEvent(args);
            }
        }

        /// <summary>
        /// 增益变更回调
        /// </summary>
        private static void OnGainChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ExposureGainView control)
            {
                var args = new RoutedPropertyChangedEventArgs<double>(
                    (double)e.OldValue,
                    (double)e.NewValue,
                    GainChangedEvent);
                control.RaiseEvent(args);
            }
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 设置曝光时间范围限制
        /// </summary>
        public void SetExposureRange(double min, double max)
        {
            // 可扩展：添加范围验证逻辑
        }

        /// <summary>
        /// 设置增益范围限制
        /// </summary>
        public void SetGainRange(double min, double max)
        {
            // 可扩展：添加范围验证逻辑
        }

        /// <summary>
        /// 重置为默认值
        /// </summary>
        public void ResetToDefault()
        {
            ExposureTime = 10000.0;
            Gain = 1.0;
        }

        #endregion
    }
}