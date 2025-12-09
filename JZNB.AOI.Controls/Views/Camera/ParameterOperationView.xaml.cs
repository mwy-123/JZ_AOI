using JZNB.AOI.Globals.Camera.Adapter;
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
    /// 参数操作模块 - 提供相机参数的读取和保存功能
    /// </summary>
    public partial class ParameterOperationView : UserControl
    {
        #region 依赖属性
        /// <summary>
        /// 选中的相机
        /// </summary>
        public static readonly DependencyProperty SelectedCameraProperty =
            DependencyProperty.Register(
                nameof(SelectedCamera),
                typeof(ICamera),                   // 属性类型 单个相机对象
                typeof(ParameterOperationView),
                new FrameworkPropertyMetadata(  // 使用Framework元数据（功能更多）
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));   

        public ICamera? SelectedCamera
        {
            get => (ICamera?)GetValue(SelectedCameraProperty);
            set => SetValue(SelectedCameraProperty, value);
        }


        /// <summary>
        /// 读取参数命令
        /// </summary>
        public static readonly DependencyProperty ReadParametersCommandProperty =
            DependencyProperty.Register(
                nameof(ReadParametersCommand),
                typeof(ICommand),
                typeof(ParameterOperationView),
                new PropertyMetadata(null));

        public ICommand? ReadParametersCommand
        {
            get => (ICommand?)GetValue(ReadParametersCommandProperty);
            set => SetValue(ReadParametersCommandProperty, value);
        }

        /// <summary>
        /// 保存参数命令
        /// </summary>
        public static readonly DependencyProperty SaveParametersCommandProperty =
            DependencyProperty.Register(
                nameof(SaveParametersCommand),
                typeof(ICommand),
                typeof(ParameterOperationView),
                new PropertyMetadata(null));

        public ICommand? SaveParametersCommand
        {
            get => (ICommand?)GetValue(SaveParametersCommandProperty);
            set => SetValue(SaveParametersCommandProperty, value);
        }

        /// <summary>
        /// 是否显示读取按钮
        /// </summary>
        public static readonly DependencyProperty ShowReadButtonProperty =
            DependencyProperty.Register(
                nameof(ShowReadButton),
                typeof(bool),
                typeof(ParameterOperationView),
                new PropertyMetadata(true));

        public bool ShowReadButton
        {
            get => (bool)GetValue(ShowReadButtonProperty);
            set => SetValue(ShowReadButtonProperty, value);
        }

        /// <summary>
        /// 是否显示保存按钮
        /// </summary>
        public static readonly DependencyProperty ShowSaveButtonProperty =
            DependencyProperty.Register(
                nameof(ShowSaveButton),
                typeof(bool),
                typeof(ParameterOperationView),
                new PropertyMetadata(true));

        public bool ShowSaveButton
        {
            get => (bool)GetValue(ShowSaveButtonProperty);
            set => SetValue(ShowSaveButtonProperty, value);
        }

        /// <summary>
        /// 是否显示按钮图标
        /// </summary>
        public static readonly DependencyProperty ShowButtonIconsProperty =
            DependencyProperty.Register(
                nameof(ShowButtonIcons),
                typeof(bool),
                typeof(ParameterOperationView),
                new PropertyMetadata(true));

        public bool ShowButtonIcons
        {
            get => (bool)GetValue(ShowButtonIconsProperty);
            set => SetValue(ShowButtonIconsProperty, value);
        }

        /// <summary>
        /// 读取按钮文字
        /// </summary>
        public static readonly DependencyProperty ReadButtonTextProperty =
            DependencyProperty.Register(
                nameof(ReadButtonText),
                typeof(string),
                typeof(ParameterOperationView),
                new PropertyMetadata("读取当前参数"));

        public string ReadButtonText
        {
            get => (string)GetValue(ReadButtonTextProperty);
            set => SetValue(ReadButtonTextProperty, value);
        }

        /// <summary>
        /// 保存按钮文字
        /// </summary>
        public static readonly DependencyProperty SaveButtonTextProperty =
            DependencyProperty.Register(
                nameof(SaveButtonText),
                typeof(string),
                typeof(ParameterOperationView),
                new PropertyMetadata("保存当前参数"));

        public string SaveButtonText
        {
            get => (string)GetValue(SaveButtonTextProperty);
            set => SetValue(SaveButtonTextProperty, value);
        }

        /// <summary>
        /// 读取按钮样式
        /// </summary>
        public static readonly DependencyProperty ReadButtonStyleProperty =
            DependencyProperty.Register(
                nameof(ReadButtonStyle),
                typeof(Style),
                typeof(ParameterOperationView),
                new PropertyMetadata(null));

        public Style? ReadButtonStyle
        {
            get => (Style?)GetValue(ReadButtonStyleProperty);
            set => SetValue(ReadButtonStyleProperty, value);
        }

        /// <summary>
        /// 保存按钮样式
        /// </summary>
        public static readonly DependencyProperty SaveButtonStyleProperty =
            DependencyProperty.Register(
                nameof(SaveButtonStyle),
                typeof(Style),
                typeof(ParameterOperationView),
                new PropertyMetadata(null));

        public Style? SaveButtonStyle
        {
            get => (Style?)GetValue(SaveButtonStyleProperty);
            set => SetValue(SaveButtonStyleProperty, value);
        }

        /// <summary>
        /// 按钮间距
        /// </summary>
        public static readonly DependencyProperty ButtonSpacingProperty =
            DependencyProperty.Register(
                nameof(ButtonSpacing),
                typeof(double),
                typeof(ParameterOperationView),
                new PropertyMetadata(15.0));

        public double ButtonSpacing
        {
            get => (double)GetValue(ButtonSpacingProperty);
            set => SetValue(ButtonSpacingProperty, value);
        }

        #endregion

        #region 路由事件

        /// <summary>
        /// 参数读取完成事件
        /// </summary>
        public static readonly RoutedEvent ParametersReadEvent =
            EventManager.RegisterRoutedEvent(
                nameof(ParametersRead),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(ParameterOperationView));

        public event RoutedEventHandler ParametersRead
        {
            add => AddHandler(ParametersReadEvent, value);
            remove => RemoveHandler(ParametersReadEvent, value);
        }

        /// <summary>
        /// 参数保存完成事件
        /// </summary>
        public static readonly RoutedEvent ParametersSavedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(ParametersSaved),
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(ParameterOperationView));

        public event RoutedEventHandler ParametersSaved
        {
            add => AddHandler(ParametersSavedEvent, value);
            remove => RemoveHandler(ParametersSavedEvent, value);
        }

        #endregion

        #region 构造函数

        public ParameterOperationView()
        {
            InitializeComponent();
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 触发参数读取完成事件
        /// </summary>
        public void RaiseParametersRead()
        {
            RaiseEvent(new RoutedEventArgs(ParametersReadEvent, this));
        }

        /// <summary>
        /// 触发参数保存完成事件
        /// </summary>
        public void RaiseParametersSaved()
        {
            RaiseEvent(new RoutedEventArgs(ParametersSavedEvent, this));
        }

        /// <summary>
        /// 设置紧凑模式（隐藏图标，缩短文字）
        /// </summary>
        public void SetCompactMode(bool isCompact)
        {
            ShowButtonIcons = !isCompact;
            if (isCompact)
            {
                ReadButtonText = "读取";
                SaveButtonText = "保存";
            }
            else
            {
                ReadButtonText = "读取当前参数";
                SaveButtonText = "保存当前参数";
            }
        }

        #endregion
    }
}
