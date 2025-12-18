using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace JZNB.AOI.Controls.Views.Camera
{
    /// <summary>
    /// LightIntensityView.xaml 的交互逻辑
    /// </summary>
    public partial class LightIntensityView : UserControl
    {
        #region 依赖属性

        /// <summary>
        /// 当前亮度值
        /// </summary>
        public static readonly DependencyProperty CurrentIntensityProperty =
            DependencyProperty.Register(
                nameof(CurrentIntensity),
                typeof(double),
                typeof(LightIntensityView),
                new FrameworkPropertyMetadata(
                    0.0,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnCurrentIntensityChanged));

        public double CurrentIntensity
        {
            get => (double)GetValue(CurrentIntensityProperty);
            set => SetValue(CurrentIntensityProperty, value);
        }

        /// <summary>
        /// 最小亮度值
        /// </summary>
        public static readonly DependencyProperty MinIntensityProperty =
            DependencyProperty.Register(
                nameof(MinIntensity),
                typeof(double),
                typeof(LightIntensityView),
                new PropertyMetadata(0.0));

        public double MinIntensity
        {
            get => (double)GetValue(MinIntensityProperty);
            set => SetValue(MinIntensityProperty, value);
        }

        /// <summary>
        /// 最大亮度值
        /// </summary>
        public static readonly DependencyProperty MaxIntensityProperty =
            DependencyProperty.Register(
                nameof(MaxIntensity),
                typeof(double),
                typeof(LightIntensityView),
                new PropertyMetadata(255.0));

        public double MaxIntensity
        {
            get => (double)GetValue(MaxIntensityProperty);
            set => SetValue(MaxIntensityProperty, value);
        }

        /// <summary>
        /// 是否已连接/可用
        /// </summary>
        public static readonly DependencyProperty IsConnectedProperty =
            DependencyProperty.Register(
                nameof(IsConnected),
                typeof(bool),
                typeof(LightIntensityView),
                new PropertyMetadata(false));

        public bool IsConnected
        {
            get => (bool)GetValue(IsConnectedProperty);
            set => SetValue(IsConnectedProperty, value);
        }

        /// <summary>
        /// 是否显示最小/最大图标
        /// </summary>
        public static readonly DependencyProperty ShowMinMaxIconsProperty =
            DependencyProperty.Register(
                nameof(ShowMinMaxIcons),
                typeof(bool),
                typeof(LightIntensityView),
                new PropertyMetadata(true));

        public bool ShowMinMaxIcons
        {
            get => (bool)GetValue(ShowMinMaxIconsProperty);
            set => SetValue(ShowMinMaxIconsProperty, value);
        }

        /// <summary>
        /// 数值输入框宽度
        /// </summary>
        public static readonly DependencyProperty NumericBoxWidthProperty =
            DependencyProperty.Register(
                nameof(NumericBoxWidth),
                typeof(double),
                typeof(LightIntensityView),
                new PropertyMetadata(90.0));

        public double NumericBoxWidth
        {
            get => (double)GetValue(NumericBoxWidthProperty);
            set => SetValue(NumericBoxWidthProperty, value);
        }



        /// <summary>
        /// 数值输入框高度
        /// </summary>
        public static readonly DependencyProperty NumericBoxHeightProperty =
            DependencyProperty.Register(
                nameof(NumericBoxHeight),
                typeof(double),
                typeof(LightIntensityView),
                new PropertyMetadata(26.0));

        public double NumericBoxHeight
        {
            get => (double)GetValue(NumericBoxHeightProperty);
            set => SetValue(NumericBoxHeightProperty, value);
        }

        /// <summary>
        /// 步进值
        /// </summary>
        public static readonly DependencyProperty IncrementProperty =
            DependencyProperty.Register(
                nameof(Increment),
                typeof(double),
                typeof(LightIntensityView),
                new PropertyMetadata(1.0));

        public double Increment
        {
            get => (double)GetValue(IncrementProperty);
            set => SetValue(IncrementProperty, value);
        }

        /// <summary>
        /// 小数位数
        /// </summary>
        public static readonly DependencyProperty DecimalPlacesProperty =
            DependencyProperty.Register(
                nameof(DecimalPlaces),
                typeof(int),
                typeof(LightIntensityView),
                new PropertyMetadata(0));

        public int DecimalPlaces
        {
            get => (int)GetValue(DecimalPlacesProperty);
            set => SetValue(DecimalPlacesProperty, value);
        }

        /// <summary>
        /// 滑块刻度频率
        /// </summary>
        public static readonly DependencyProperty TickFrequencyProperty =
            DependencyProperty.Register(
                nameof(TickFrequency),
                typeof(double),
                typeof(LightIntensityView),
                new PropertyMetadata(1.0));

        public double TickFrequency
        {
            get => (double)GetValue(TickFrequencyProperty);
            set => SetValue(TickFrequencyProperty, value);
        }

        /// <summary>
        /// 亮度变化命令
        /// </summary>
        public static readonly DependencyProperty IntensityChangedCommandProperty =
            DependencyProperty.Register(
                nameof(IntensityChangedCommand),
                typeof(ICommand),
                typeof(LightIntensityView),
                new PropertyMetadata(null));

        public ICommand? IntensityChangedCommand
        {
            get => (ICommand?)GetValue(IntensityChangedCommandProperty);
            set => SetValue(IntensityChangedCommandProperty, value);
        }

        /// <summary>
        /// 单位文本
        /// </summary>
        public static readonly DependencyProperty UnitTextProperty =
            DependencyProperty.Register(
                nameof(UnitText),
                typeof(string),
                typeof(LightIntensityView),
                new PropertyMetadata(string.Empty));

        public string UnitText
        {
            get => (string)GetValue(UnitTextProperty);
            set => SetValue(UnitTextProperty, value);
        }

        /// <summary>
        /// 是否显示单位
        /// </summary>
        public static readonly DependencyProperty ShowUnitProperty =
            DependencyProperty.Register(
                nameof(ShowUnit),
                typeof(bool),
                typeof(LightIntensityView),
                new PropertyMetadata(false));

        public bool ShowUnit
        {
            get => (bool)GetValue(ShowUnitProperty);
            set => SetValue(ShowUnitProperty, value);
        }

        #endregion

        #region 路由事件

        /// <summary>
        /// 亮度值变更事件
        /// </summary>
        public static readonly RoutedEvent IntensityChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(IntensityChanged),
                RoutingStrategy.Bubble,
                typeof(RoutedPropertyChangedEventHandler<double>),
                typeof(LightIntensityView));

        public event RoutedPropertyChangedEventHandler<double> IntensityChanged
        {
            add => AddHandler(IntensityChangedEvent, value);
            remove => RemoveHandler(IntensityChangedEvent, value);
        }

        #endregion

        #region 构造函数

        public LightIntensityView()
        {
            InitializeComponent();
        }

        #endregion

        #region 依赖属性变更回调

        private static void OnCurrentIntensityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is LightIntensityView control)
            {
                double oldValue = (double)e.OldValue;
                double newValue = (double)e.NewValue;

                // 触发路由事件
                var args = new RoutedPropertyChangedEventArgs<double>(oldValue, newValue, IntensityChangedEvent);
                control.RaiseEvent(args);

                // 执行命令
                if (control.IntensityChangedCommand?.CanExecute(newValue) == true)
                {
                    control.IntensityChangedCommand.Execute(newValue);
                }
            }
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 设置为最小值
        /// </summary>
        public void SetToMinimum()
        {
            CurrentIntensity = MinIntensity;
        }

        /// <summary>
        /// 设置为最大值
        /// </summary>
        public void SetToMaximum()
        {
            CurrentIntensity = MaxIntensity;
        }

        /// <summary>
        /// 设置为中间值
        /// </summary>
        public void SetToMiddle()
        {
            CurrentIntensity = (MinIntensity + MaxIntensity) / 2;
        }

        #endregion
    }
}
