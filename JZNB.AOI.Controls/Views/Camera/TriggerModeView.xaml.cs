using JZNB.AOI.Common;
using JZNB.AOI.Globals.Camera.Adapter;
using JZNB.AOI.Model.Camera;
using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace JZNB.AOI.Controls.Views.Camera
{
    /// <summary>
    /// 触发模式模块 - 提供相机触发模式配置功能
    /// </summary>
    public partial class TriggerModeView : UserControl
    {
        #region 依赖属性 - RadioButton组名
        /// <summary>
        /// 当前选择的相机
        /// </summary>
        public static readonly DependencyProperty SelectedCameraProperty =
            DependencyProperty.Register(
                nameof(SelectedCamera),
                typeof(ICamera),
                typeof(TriggerModeView),
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
        public ICamera? SelectedCamera
        {
            get { return (ICamera)GetValue(SelectedCameraProperty); }
            set { SetValue(SelectedCameraProperty, value); }
        }

        #endregion

        #region 依赖属性 - 触发参数

        /// <summary>
        /// 触发模式
        /// </summary>
        public static readonly DependencyProperty TriggerModeProperty =
            DependencyProperty.Register(
                nameof(TriggerMode),
                typeof(TriggerMode),
                typeof(TriggerModeView),
                new FrameworkPropertyMetadata(
                    TriggerMode.Off,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnTriggerModeChanged));

        /// <summary>
        /// 触发模式
        /// </summary>
        public TriggerMode TriggerMode
        {
            get => (TriggerMode)GetValue(TriggerModeProperty);
            set => SetValue(TriggerModeProperty, value);
        }

        /// <summary>
        /// 触发源
        /// </summary>
        public static readonly DependencyProperty TriggerSourceProperty =
            DependencyProperty.Register(
                nameof(TriggerSource),
                typeof(TriggerSource),
                typeof(TriggerModeView),
                new FrameworkPropertyMetadata(
                    TriggerSource.Software,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>
        /// 触发源
        /// </summary>
        public TriggerSource TriggerSource
        {
            get => (TriggerSource)GetValue(TriggerSourceProperty);
            set => SetValue(TriggerSourceProperty, value);
        }

        /// <summary>
        /// 触发激活方式
        /// </summary>
        public static readonly DependencyProperty TriggerActivationProperty =
            DependencyProperty.Register(
                nameof(TriggerActivation),
                typeof(TriggerActivation),
                typeof(TriggerModeView),
                new FrameworkPropertyMetadata(
                    TriggerActivation.RisingEdge,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>
        /// 触发激活方式
        /// </summary>
        public TriggerActivation TriggerActivation
        {
            get => (TriggerActivation)GetValue(TriggerActivationProperty);
            set => SetValue(TriggerActivationProperty, value);
        }

        /// <summary>
        /// 帧周期
        /// </summary>
        public static readonly DependencyProperty FramePeriodProperty =
            DependencyProperty.Register(
                nameof(FramePeriod),
                typeof(double),
                typeof(TriggerModeView),
                new FrameworkPropertyMetadata(
                    10000.0,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>
        /// 帧周期
        /// </summary>
        public double FramePeriod
        {
            get => (double)GetValue(FramePeriodProperty);
            set => SetValue(FramePeriodProperty, value);
        }

        /// <summary>
        /// 设备曝光时间/脉宽
        /// </summary>
        public static readonly DependencyProperty DeviceExposureTimeProperty =
            DependencyProperty.Register(
                nameof(DeviceExposureTime),
                typeof(double),
                typeof(TriggerModeView),
                new FrameworkPropertyMetadata(
                    1000.0,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>
        /// 设备曝光时间/脉宽
        /// </summary>
        public double DeviceExposureTime
        {
            get => (double)GetValue(DeviceExposureTimeProperty);
            set => SetValue(DeviceExposureTimeProperty, value);
        }

        /// <summary>
        /// 脉冲数量
        /// </summary>
        public static readonly DependencyProperty PulseNumberProperty =
            DependencyProperty.Register(
                nameof(PulseNumber),
                typeof(long),
                typeof(TriggerModeView),
                new FrameworkPropertyMetadata(
                    1L,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>
        /// 脉冲数量
        /// </summary>
        public long PulseNumber
        {
            get => (long)GetValue(PulseNumberProperty);
            set => SetValue(PulseNumberProperty, value);
        }

        /// <summary>
        /// 硬件触发输入端口
        /// </summary>
        public static readonly DependencyProperty HardwareTriggerInputProperty =
            DependencyProperty.Register(
                nameof(HardwareTriggerInput),
                typeof(string),
                typeof(TriggerModeView),
                new FrameworkPropertyMetadata(
                    "IIN11",
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        public string HardwareTriggerInput
        {
            get => (string)GetValue(HardwareTriggerInputProperty);
            set => SetValue(HardwareTriggerInputProperty, value);
        }

        #endregion

        #region 依赖属性 - 枚举源

        /// <summary>
        /// 触发模式枚举源
        /// </summary>
        public static readonly DependencyProperty TriggerModesProperty =
            DependencyProperty.Register(
                nameof(TriggerModes),
                typeof(Array),
                typeof(TriggerModeView),
                new PropertyMetadata(Enum.GetValues(typeof(TriggerMode))));

        /// <summary>
        /// 触发模式枚举源
        /// </summary>
        public Array TriggerModes
        {
            get => (Array)GetValue(TriggerModesProperty);
            set => SetValue(TriggerModesProperty, value);
        }

        /// <summary>
        /// 触发源枚举源
        /// </summary>
        public static readonly DependencyProperty TriggerSourcesProperty =
            DependencyProperty.Register(
                nameof(TriggerSources),
                typeof(Array),
                typeof(TriggerModeView),
                new PropertyMetadata(Enum.GetValues(typeof(TriggerSource))));

        /// <summary>
        /// 触发源枚举源
        /// </summary>
        public Array TriggerSources
        {
            get => (Array)GetValue(TriggerSourcesProperty);
            set => SetValue(TriggerSourcesProperty, value);
        }

        /// <summary>
        /// 触发激活方式枚举源
        /// </summary>
        public static readonly DependencyProperty TriggerActivationsProperty =
            DependencyProperty.Register(
                nameof(TriggerActivations),
                typeof(Array),
                typeof(TriggerModeView),
                new PropertyMetadata(Enum.GetValues(typeof(TriggerActivation))));

        /// <summary>
        /// 触发激活方式枚举源
        /// </summary>
        public Array TriggerActivations
        {
            get => (Array)GetValue(TriggerActivationsProperty);
            set => SetValue(TriggerActivationsProperty, value);
        }

        /// <summary>
        /// 硬件触发端口列表
        /// </summary>
        public static readonly DependencyProperty HardwareTriggerPortsProperty =
            DependencyProperty.Register(
                nameof(HardwareTriggerPorts),
                typeof(ObservableCollection<string>),
                typeof(TriggerModeView),
                new PropertyMetadata(new ObservableCollection<string>
                {
                    "IIN11", "IIN12", "IIN13", "IIN14",
                    "IIN21", "IIN22", "IIN23", "IIN24"
                }));


        /// <summary>
        /// 硬件触发端口列表
        /// </summary>
        public ObservableCollection<string> HardwareTriggerPorts
        {
            get => (ObservableCollection<string>)GetValue(HardwareTriggerPortsProperty);
            set => SetValue(HardwareTriggerPortsProperty, value);
        }

        #endregion

        #region 依赖属性 - 命令

        /// <summary>
        /// 配置自由运行模式命令
        /// </summary>
        public static readonly DependencyProperty ConfigureFreeRunCommandProperty =
            DependencyProperty.Register(
                nameof(ConfigureFreeRunCommand),
                typeof(ICommand),
                typeof(TriggerModeView),
                new PropertyMetadata(null));

        /// <summary>
        /// 配置自由运行模式命令
        /// </summary>
        public ICommand? ConfigureFreeRunCommand
        {
            get => (ICommand?)GetValue(ConfigureFreeRunCommandProperty);
            set => SetValue(ConfigureFreeRunCommandProperty, value);
        }

        /// <summary>
        /// 配置软件触发模式命令
        /// </summary>
        public static readonly DependencyProperty ConfigureSoftwareTriggerCommandProperty =
            DependencyProperty.Register(
                nameof(ConfigureSoftwareTriggerCommand),
                typeof(ICommand),
                typeof(TriggerModeView),
                new PropertyMetadata(null));

        /// <summary>
        /// 配置软件触发模式命令
        /// </summary>
        public ICommand? ConfigureSoftwareTriggerCommand
        {
            get => (ICommand?)GetValue(ConfigureSoftwareTriggerCommandProperty);
            set => SetValue(ConfigureSoftwareTriggerCommandProperty, value);
        }

        /// <summary>
        /// 配置硬件触发模式命令
        /// </summary>
        public static readonly DependencyProperty ConfigureHardwareTriggerCommandProperty =
            DependencyProperty.Register(
                nameof(ConfigureHardwareTriggerCommand),
                typeof(ICommand),
                typeof(TriggerModeView),
                new PropertyMetadata(null));

        /// <summary>
        /// 配置硬件触发模式命令
        /// </summary>
        public ICommand? ConfigureHardwareTriggerCommand
        {
            get => (ICommand?)GetValue(ConfigureHardwareTriggerCommandProperty);
            set => SetValue(ConfigureHardwareTriggerCommandProperty, value);
        }

        /// <summary>
        /// UI触发模式变更命令 - 当选择模式改变时触发
        /// </summary>
        public static readonly DependencyProperty UITriggerModeChangedCommandProperty =
            DependencyProperty.Register(
                nameof(UITriggerModeChangedCommand),
                typeof(ICommand),
                typeof(TriggerModeView),
                new PropertyMetadata(null));

        /// <summary>
        /// UI触发模式变更命令 - 当选择模式改变时触发
        /// </summary>
        public ICommand? UITriggerModeChangedCommand
        {
            get => (ICommand?)GetValue(UITriggerModeChangedCommandProperty);
            set => SetValue(UITriggerModeChangedCommandProperty, value);
        }

        #endregion

        #region 依赖属性 - 外观

        /// <summary>
        /// 是否可用
        /// </summary>
        public static readonly new DependencyProperty IsEnabledProperty =
            DependencyProperty.Register(
                nameof(IsEnabled),
                typeof(bool),
                typeof(TriggerModeView),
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
                typeof(TriggerModeView),
                new PropertyMetadata("触发参数"));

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
                typeof(TriggerModeView),
                new PropertyMetadata(true));

        public bool ShowTitle
        {
            get => (bool)GetValue(ShowTitleProperty);
            set => SetValue(ShowTitleProperty, value);
        }

        /// <summary>
        /// 是否显示详细参数
        /// </summary>
        public static readonly DependencyProperty ShowDetailParametersProperty =
            DependencyProperty.Register(
                nameof(ShowDetailParameters),
                typeof(bool),
                typeof(TriggerModeView),
                new PropertyMetadata(true));

        public bool ShowDetailParameters
        {
            get => (bool)GetValue(ShowDetailParametersProperty);
            set => SetValue(ShowDetailParametersProperty, value);
        }

        /// <summary>
        /// 标签列宽度
        /// </summary>
        public static readonly DependencyProperty LabelWidthProperty =
            DependencyProperty.Register(
                nameof(LabelWidth),
                typeof(GridLength),
                typeof(TriggerModeView),
                new PropertyMetadata(new GridLength(80)));

        public GridLength LabelWidth
        {
            get => (GridLength)GetValue(LabelWidthProperty);
            set => SetValue(LabelWidthProperty, value);
        }

        #endregion

        #region 路由事件

        /// <summary>
        /// 触发模式变更事件
        /// </summary>
        public static readonly RoutedEvent TriggerModeChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(TriggerModeChanged),
                RoutingStrategy.Bubble,
                typeof(RoutedPropertyChangedEventHandler<TriggerMode>),
                typeof(TriggerModeView));

        /// <summary>
        /// 触发模式变更事件
        /// </summary>
        public event RoutedPropertyChangedEventHandler<TriggerMode> TriggerModeChanged
        {
            add => AddHandler(TriggerModeChangedEvent, value);
            remove => RemoveHandler(TriggerModeChangedEvent, value);
        }

        /// <summary>
        /// UI触发模式变更事件
        /// </summary>
        public static readonly RoutedEvent UITriggerModeChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(UITriggerModeChanged),
                RoutingStrategy.Bubble,
                typeof(RoutedPropertyChangedEventHandler<CollectMode>),
                typeof(TriggerModeView));

        /// <summary>
        /// UI触发模式变更事件
        /// </summary>
        public event RoutedPropertyChangedEventHandler<CollectMode> UITriggerModeChanged
        {
            add => AddHandler(UITriggerModeChangedEvent, value);
            remove => RemoveHandler(UITriggerModeChangedEvent, value);
        }

        #endregion

        #region 构造函数

        public TriggerModeView()
        {
            InitializeComponent();
        }

        #endregion

        #region 依赖属性变更回调

        /// <summary>
        /// 触发模式变更回调
        /// </summary>
        private static void OnTriggerModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TriggerModeView control)
            {
                var args = new RoutedPropertyChangedEventArgs<TriggerMode>(
                    (TriggerMode)e.OldValue,
                    (TriggerMode)e.NewValue,
                    TriggerModeChangedEvent);
                control.RaiseEvent(args);
            }
        }


        #endregion

        #region 公共方法

        #endregion
    }
}