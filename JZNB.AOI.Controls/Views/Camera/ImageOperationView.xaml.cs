using CommunityToolkit.Mvvm.Input;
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
    public partial class ImageOperationView : UserControl
    {
        #region 依赖属性

        /// <summary>
        /// 自适应窗口命令
        /// </summary>
        public static readonly DependencyProperty FitWindowCommandProperty =
            DependencyProperty.Register(
                nameof(FitWindowCommand),
                typeof(ICommand),
                typeof(ImageOperationView),
                new PropertyMetadata(null));

        public ICommand FitWindowCommand
        {
            get => (ICommand)GetValue(FitWindowCommandProperty);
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
                new PropertyMetadata(null));

        public ICommand Zoom1To1Command
        {
            get => (ICommand)GetValue(Zoom1To1CommandProperty);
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
                new PropertyMetadata(null));

        public ICommand CrosshairCommand
        {
            get => (ICommand)GetValue(CrosshairCommandProperty);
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
                new PropertyMetadata(null));

        public ICommand GridCommand
        {
            get => (ICommand)GetValue(GridCommandProperty);
            set => SetValue(GridCommandProperty, value);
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

        public ICommand SaveImageCommand
        {
            get => (ICommand)GetValue(SaveImageCommandProperty);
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

        public ICommand LoadImageCommand
        {
            get => (ICommand)GetValue(LoadImageCommandProperty);
            set => SetValue(LoadImageCommandProperty, value);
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

        public ICommand DrawRectangleCommand
        {
            get => (ICommand)GetValue(DrawRectangleCommandProperty);
            set => SetValue(DrawRectangleCommandProperty, value);
        }

        /// <summary>
        /// 绘制旋转矩形命令
        /// </summary>
        public static readonly DependencyProperty DrawRotatedRectangleCommandProperty =
            DependencyProperty.Register(nameof(DrawRotatedRectangleCommand), typeof(ICommand), typeof(ImageOperationView));

        public ICommand DrawRotatedRectangleCommand
        {
            get => (ICommand)GetValue(DrawRotatedRectangleCommandProperty);
            set => SetValue(DrawRotatedRectangleCommandProperty, value);
        }

        /// <summary>
        /// 绘制圆形命令
        /// </summary>
        public static readonly DependencyProperty DrawCircleCommandProperty =
            DependencyProperty.Register(nameof(DrawCircleCommand), typeof(ICommand), typeof(ImageOperationView));

        public ICommand DrawCircleCommand
        {
            get => (ICommand)GetValue(DrawCircleCommandProperty);
            set => SetValue(DrawCircleCommandProperty, value);
        }

        /// <summary>
        /// 绘制椭圆命令
        /// </summary>
        public static readonly DependencyProperty DrawEllipseCommandProperty =
            DependencyProperty.Register(nameof(DrawEllipseCommand), typeof(ICommand), typeof(ImageOperationView));

        public ICommand DrawEllipseCommand
        {
            get => (ICommand)GetValue(DrawEllipseCommandProperty);
            set => SetValue(DrawEllipseCommandProperty, value);
        }


        /// <summary>
        /// 橡皮擦工具命令
        /// </summary>
        public static readonly DependencyProperty EraserToolCommandProperty =
            DependencyProperty.Register(nameof(EraserToolCommand), typeof(ICommand), typeof(ImageOperationView));

        public ICommand EraserToolCommand
        {
            get => (ICommand)GetValue(EraserToolCommandProperty);
            set => SetValue(EraserToolCommandProperty, value);
        }

        
        #endregion


        #region 构造函数

        public ImageOperationView()
        {
            InitializeComponent();
        }

        #endregion
    }
}