using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Globals.Light;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Light;
using JZNB.AOI.Service.Light;
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace JZNB.AOI.Controls.Views.Camera
{
    /// <summary>
    /// 红外光源控制模块 - 提供光源开关、亮度调节、触发模式设置功能
    /// </summary>
    public partial class RedLightControlView : UserControl, INotifyPropertyChanged
    {
        #region 私有字段

        private readonly string LogSource = "RedLightControlView";

        private ICommand _defaultLightOnCommand;
        private ICommand _defaultLightOffCommand;
        private ICommand _defaultSetIntensityCommand;
        private ICommand _defaultSetNormalModeCommand;
        private ICommand _defaultSetTriggerModeCommand;

        #endregion

        #region 依赖属性 - 显示配置

        /// <summary>
        /// 是否显示标题
        /// </summary>
        public static readonly DependencyProperty ShowTitleProperty =
            DependencyProperty.Register(
                nameof(ShowTitle),
                typeof(bool),
                typeof(RedLightControlView),
                new PropertyMetadata(true));

        public bool ShowTitle
        {
            get => (bool)GetValue(ShowTitleProperty);
            set => SetValue(ShowTitleProperty, value);
        }

        /// <summary>
        /// 标题
        /// </summary>
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(
                nameof(Title),
                typeof(string),
                typeof(RedLightControlView),
                new PropertyMetadata("红外光源"));

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        #endregion

        #region 依赖属性 - 光源服务

        /// <summary>
        /// 光源控制服务
        /// </summary>
        public static readonly DependencyProperty LightServiceProperty =
            DependencyProperty.Register(
                nameof(LightService),
                typeof(ILightService),
                typeof(RedLightControlView),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnLightServiceChanged));

        public ILightService LightService
        {
            get => (ILightService)GetValue(LightServiceProperty);
            set => SetValue(LightServiceProperty, value);
        }


        public static readonly DependencyProperty SelectLightTableProperty =
            DependencyProperty.Register(
                nameof(SelectLightTable), 
                typeof(ILightControl), 
                typeof(RedLightControlView), 
                new FrameworkPropertyMetadata(null,FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        /// <summary>
        /// 当前选择的光源对象
        /// </summary>
        public ILightControl SelectLightTable
        {
            get { return (ILightControl)GetValue(SelectLightTableProperty); }
            set { SetValue(SelectLightTableProperty, value); }
        }

        #endregion

        #region 依赖属性 - 光源状态

        /// <summary>
        /// 光源是否开启
        /// </summary>
        public static readonly DependencyProperty IsLightOnProperty =
            DependencyProperty.Register(
                nameof(IsLightOn),
                typeof(bool),
                typeof(RedLightControlView),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsLightOnChanged));

        /// <summary>
        /// 光源是否开启
        /// </summary>
        public bool IsLightOn
        {
            get => (bool)GetValue(IsLightOnProperty);
            set => SetValue(IsLightOnProperty, value);
        }

        /// <summary>
        /// 开启按钮是否可用
        /// </summary>
        public static readonly DependencyProperty IsLightOnEnabledProperty =
            DependencyProperty.Register(
                nameof(IsLightOnEnabled),
                typeof(bool),
                typeof(RedLightControlView),
                new PropertyMetadata(true));


        /// <summary>
        /// 开启按钮是否可用
        /// </summary>
        public bool IsLightOnEnabled
        {
            get => (bool)GetValue(IsLightOnEnabledProperty);
            private set => SetValue(IsLightOnEnabledProperty, value);
        }

        /// <summary>
        /// 关闭按钮是否可用
        /// </summary>
        public static readonly DependencyProperty IsLightOffEnabledProperty =
            DependencyProperty.Register(
                nameof(IsLightOffEnabled),
                typeof(bool),
                typeof(RedLightControlView),
                new PropertyMetadata(false));


        /// <summary>
        /// 关闭按钮是否可用
        /// </summary>
        public bool IsLightOffEnabled
        {
            get => (bool)GetValue(IsLightOffEnabledProperty);
            private set => SetValue(IsLightOffEnabledProperty, value);
        }

        #endregion

        #region 依赖属性 - 亮度

        /// <summary>
        /// 亮度值
        /// </summary>
        public static readonly DependencyProperty IntensityProperty =
            DependencyProperty.Register(
                nameof(Intensity),
                typeof(int),
                typeof(RedLightControlView),
                new FrameworkPropertyMetadata(128, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIntensityChanged));


        /// <summary>
        /// 亮度值
        /// </summary>
        public int Intensity
        {
            get => (int)GetValue(IntensityProperty);
            set => SetValue(IntensityProperty, value);
        }

        /// <summary>
        /// 最小亮度
        /// </summary>
        public static readonly DependencyProperty MinIntensityProperty =
            DependencyProperty.Register(
                nameof(MinIntensity),
                typeof(int),
                typeof(RedLightControlView),
                new PropertyMetadata(0));


        /// <summary>
        /// 最小亮度
        /// </summary>
        public int MinIntensity
        {
            get => (int)GetValue(MinIntensityProperty);
            set => SetValue(MinIntensityProperty, value);
        }

        /// <summary>
        /// 最大亮度
        /// </summary>
        public static readonly DependencyProperty MaxIntensityProperty =
            DependencyProperty.Register(
                nameof(MaxIntensity),
                typeof(int),
                typeof(RedLightControlView),
                new PropertyMetadata(255));


        /// <summary>
        /// 最大亮度
        /// </summary>
        public int MaxIntensity
        {
            get => (int)GetValue(MaxIntensityProperty);
            set => SetValue(MaxIntensityProperty, value);
        }

        #endregion

        #region 依赖属性 - 触发模式

        /// <summary>
        /// 是否为常亮模式
        /// </summary>
        public static readonly DependencyProperty IsNormallyOnModeProperty =
            DependencyProperty.Register(
                nameof(IsNormallyOnMode),
                typeof(bool),
                typeof(RedLightControlView),
                new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnTriggerModeChanged));


        /// <summary>
        /// 是否为常亮模式
        /// </summary>
        public bool IsNormallyOnMode
        {
            get => (bool)GetValue(IsNormallyOnModeProperty);
            set => SetValue(IsNormallyOnModeProperty, value);
        }

        /// <summary>
        /// 是否为触发模式
        /// </summary>
        public static readonly DependencyProperty IsTriggerModeProperty =
            DependencyProperty.Register(
                nameof(IsTriggerMode),
                typeof(bool),
                typeof(RedLightControlView),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));


        /// <summary>
        /// 是否为触发模式
        /// </summary>
        public bool IsTriggerMode
        {
            get => (bool)GetValue(IsTriggerModeProperty);
            set => SetValue(IsTriggerModeProperty, value);
        }

        #endregion

        #region 计算属性

        /// <summary>
        /// 光源状态文本
        /// </summary>
        public string LightStatusText => IsLightOn ? "已开启" : "已关闭";

        /// <summary>
        /// 光源图标
        /// </summary>
        public string LightIcon => IsLightOn ? "LightbulbOn" : "LightbulbOutline";

        #endregion

        #region 依赖属性 - 外部命令

        /// <summary>
        /// 开启光源命令
        /// </summary>
        public static readonly DependencyProperty LightOnCommandProperty =
            DependencyProperty.Register(
                nameof(LightOnCommand),
                typeof(ICommand),
                typeof(RedLightControlView),
                new PropertyMetadata(null, (d, e) => ((RedLightControlView)d).OnPropertyChanged(nameof(EffectiveLightOnCommand))));

        public ICommand LightOnCommand
        {
            get => (ICommand)GetValue(LightOnCommandProperty);
            set => SetValue(LightOnCommandProperty, value);
        }

        /// <summary>
        /// 关闭光源命令
        /// </summary>
        public static readonly DependencyProperty LightOffCommandProperty =
            DependencyProperty.Register(
                nameof(LightOffCommand),
                typeof(ICommand),
                typeof(RedLightControlView),
                new PropertyMetadata(null, (d, e) => ((RedLightControlView)d).OnPropertyChanged(nameof(EffectiveLightOffCommand))));

        public ICommand LightOffCommand
        {
            get => (ICommand)GetValue(LightOffCommandProperty);
            set => SetValue(LightOffCommandProperty, value);
        }

        /// <summary>
        /// 设置亮度命令
        /// </summary>
        public static readonly DependencyProperty SetIntensityCommandProperty =
            DependencyProperty.Register(
                nameof(SetIntensityCommand),
                typeof(ICommand),
                typeof(RedLightControlView),
                new PropertyMetadata(null, (d, e) => ((RedLightControlView)d).OnPropertyChanged(nameof(EffectiveSetIntensityCommand))));

        public ICommand SetIntensityCommand
        {
            get => (ICommand)GetValue(SetIntensityCommandProperty);
            set => SetValue(SetIntensityCommandProperty, value);
        }

        /// <summary>
        /// 设置常亮模式命令
        /// </summary>
        public static readonly DependencyProperty SetNormalModeCommandProperty =
            DependencyProperty.Register(
                nameof(SetNormalModeCommand),
                typeof(ICommand),
                typeof(RedLightControlView),
                new PropertyMetadata(null, (d, e) => ((RedLightControlView)d).OnPropertyChanged(nameof(EffectiveSetNormalModeCommand))));

        public ICommand SetNormalModeCommand
        {
            get => (ICommand)GetValue(SetNormalModeCommandProperty);
            set => SetValue(SetNormalModeCommandProperty, value);
        }

        /// <summary>
        /// 设置触发模式命令
        /// </summary>
        public static readonly DependencyProperty SetTriggerModeCommandProperty =
            DependencyProperty.Register(
                nameof(SetTriggerModeCommand),
                typeof(ICommand),
                typeof(RedLightControlView),
                new PropertyMetadata(null, (d, e) => ((RedLightControlView)d).OnPropertyChanged(nameof(EffectiveSetTriggerModeCommand))));

        public ICommand SetTriggerModeCommand
        {
            get => (ICommand)GetValue(SetTriggerModeCommandProperty);
            set => SetValue(SetTriggerModeCommandProperty, value);
        }

        #endregion

        #region 有效命令

        public ICommand EffectiveLightOnCommand => LightOnCommand ?? _defaultLightOnCommand;
        public ICommand EffectiveLightOffCommand => LightOffCommand ?? _defaultLightOffCommand;
        public ICommand EffectiveSetIntensityCommand => SetIntensityCommand ?? _defaultSetIntensityCommand;
        public ICommand EffectiveSetNormalModeCommand => SetNormalModeCommand ?? _defaultSetNormalModeCommand;
        public ICommand EffectiveSetTriggerModeCommand => SetTriggerModeCommand ?? _defaultSetTriggerModeCommand;

        #endregion

        #region 路由事件

        /// <summary>
        /// 光源开关状态变更事件
        /// </summary>
        public static readonly RoutedEvent LightSwitchStateChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(LightSwitchStateChanged),
                RoutingStrategy.Bubble,
                typeof(RoutedPropertyChangedEventHandler<bool>),
                typeof(RedLightControlView));

        public event RoutedPropertyChangedEventHandler<bool> LightSwitchStateChanged
        {
            add => AddHandler(LightSwitchStateChangedEvent, value);
            remove => RemoveHandler(LightSwitchStateChangedEvent, value);
        }

        /// <summary>
        /// 亮度变更事件
        /// </summary>
        public static readonly RoutedEvent IntensityChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(IntensityChanged),
                RoutingStrategy.Bubble,
                typeof(RoutedPropertyChangedEventHandler<int>),
                typeof(RedLightControlView));

        public event RoutedPropertyChangedEventHandler<int> IntensityChanged
        {
            add => AddHandler(IntensityChangedEvent, value);
            remove => RemoveHandler(IntensityChangedEvent, value);
        }

        /// <summary>
        /// 触发模式变更事件
        /// </summary>
        public static readonly RoutedEvent TriggerModeChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(TriggerModeChanged),
                RoutingStrategy.Bubble,
                typeof(RoutedPropertyChangedEventHandler<bool>),
                typeof(RedLightControlView));

        public event RoutedPropertyChangedEventHandler<bool> TriggerModeChanged
        {
            add => AddHandler(TriggerModeChangedEvent, value);
            remove => RemoveHandler(TriggerModeChangedEvent, value);
        }

        #endregion

        #region 构造函数

        public RedLightControlView()
        {
            InitializeDefaultCommands();
            InitializeComponent();
            UpdateLightSwitchButtonState();
        }

        private void InitializeDefaultCommands()
        {
            _defaultLightOnCommand = new RelayCommand(DefaultLightOn);
            _defaultLightOffCommand = new RelayCommand(DefaultLightOff);
            _defaultSetIntensityCommand = new RelayCommand(DefaultSetIntensity);
            _defaultSetNormalModeCommand = new RelayCommand(DefaultSetNormalMode);
            _defaultSetTriggerModeCommand = new RelayCommand(DefaultSetTriggerMode);
        }

        #endregion

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion

        #region 依赖属性变更回调

        private static void OnLightServiceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RedLightControlView control && e.NewValue is RedLightController lightTable)
            {

            }
        }

        private static void OnIsLightOnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RedLightControlView control)
            {
                control.UpdateLightSwitchButtonState();
                control.OnPropertyChanged(nameof(LightStatusText));
                control.OnPropertyChanged(nameof(LightIcon));

                var args = new RoutedPropertyChangedEventArgs<bool>(
                    (bool)e.OldValue,
                    (bool)e.NewValue,
                    LightSwitchStateChangedEvent);
                control.RaiseEvent(args);
            }
        }

        private static void OnIntensityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RedLightControlView control)
            {
                var args = new RoutedPropertyChangedEventArgs<int>(
                    (int)e.OldValue,
                    (int)e.NewValue,
                    IntensityChangedEvent);
                control.RaiseEvent(args);
            }
        }

        private static void OnTriggerModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RedLightControlView control)
            {
                bool isNormallyOn = (bool)e.NewValue;
                control.IsTriggerMode = !isNormallyOn;

                var args = new RoutedPropertyChangedEventArgs<bool>(
                    (bool)e.OldValue,
                    isNormallyOn,
                    TriggerModeChangedEvent);
                control.RaiseEvent(args);
            }
        }

        #endregion

        #region 辅助方法

        private void UpdateLightSwitchButtonState()
        {
            IsLightOnEnabled = IsEnabled && !IsLightOn;
            IsLightOffEnabled = IsEnabled && IsLightOn;
        }

        private void OnRedLightStatusReceived(LightControlInfo status)
        {
            Dispatcher?.Invoke(() =>
            {
                if (status.Intensity > 0)
                {
                    Intensity = status.Intensity;
                }
                IsLightOn = status.IsOn;
                IsNormallyOnMode = status.IsInNcMode;
                IsTriggerMode = !status.IsInNcMode;
            });
        }

        #endregion

        #region 默认命令实现

        private void DefaultLightOn()
        {
            if (LightService == null) return;

            try
            {
                SelectLightTable.SetSwitch(true);
                IsLightOn = true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{ex}", LogSource);
            }
        }

        private void DefaultLightOff()
        {
            if (LightService == null) return;

            try
            {
                SelectLightTable.SetSwitch(false);
                IsLightOn = false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{ex}", LogSource);
            }
        }

        private void DefaultSetIntensity()
        {
            if (LightService == null) return;

            try
            {
                SelectLightTable.SetIntensity(Intensity);
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{ex}", LogSource);
            }
        }

        private void DefaultSetNormalMode()
        {
            if (LightService == null) return;

            try
            {
                //SelectLightTable.SetTriggerMode(true);
                IsNormallyOnMode = true;
                IsTriggerMode = false;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{ex}", LogSource);
            }
        }

        private void DefaultSetTriggerMode()
        {
            if (LightService == null) return;

            try
            {
                //if (true)
                //{

                //}
                //SelectLightTable.SetTriggerMode(false);
                //IsNormallyOnMode = false;
                //IsTriggerMode = true;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"{ex}", LogSource);
            }
        }

        #endregion
    }
}