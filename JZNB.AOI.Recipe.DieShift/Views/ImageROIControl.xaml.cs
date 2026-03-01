using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace JZNB.AOI.Recipe.DieShiftModule.Views
{
    public partial class ImageROIControl : UserControl
    {
        // 私有字段
        private int _imagePixelWidth = 1;   // 避免除以零
        private int _imagePixelHeight = 1;
        private bool _isDragging = false;

        // 依赖属性

        public static readonly DependencyProperty ImageSourceProperty =
            DependencyProperty.Register(nameof(ImageSource), typeof(ImageSource), typeof(ImageROIControl),
                new PropertyMetadata(null, OnImageSourceChanged));

        public ImageSource ImageSource
        {
            get { return (ImageSource)GetValue(ImageSourceProperty); }
            set { SetValue(ImageSourceProperty, value); }
        }

        public static readonly DependencyProperty ZoomFactorProperty =
            DependencyProperty.Register(nameof(ZoomFactor), typeof(double), typeof(ImageROIControl),
                new PropertyMetadata(1.0, OnZoomFactorChanged, CoerceZoomFactor));

        public double ZoomFactor
        {
            get { return (double)GetValue(ZoomFactorProperty); }
            set { SetValue(ZoomFactorProperty, value); }
        }

        // ROI 属性 (像素坐标)
        public static readonly DependencyProperty ROILeftProperty =
            DependencyProperty.Register(nameof(ROILeft), typeof(double), typeof(ImageROIControl),
                new PropertyMetadata(0.0, OnROIPropertyChanged));

        public double ROILeft
        {
            get { return (double)GetValue(ROILeftProperty); }
            set { SetValue(ROILeftProperty, value); }
        }

        public static readonly DependencyProperty ROITopProperty =
            DependencyProperty.Register(nameof(ROITop), typeof(double), typeof(ImageROIControl),
                new PropertyMetadata(0.0, OnROIPropertyChanged));

        public double ROITop
        {
            get { return (double)GetValue(ROITopProperty); }
            set { SetValue(ROITopProperty, value); }
        }

        public static readonly DependencyProperty ROIWidthProperty =
            DependencyProperty.Register(nameof(ROIWidth), typeof(double), typeof(ImageROIControl),
                new PropertyMetadata(50.0, OnROIPropertyChanged, CoerceROISize));

        public double ROIWidth
        {
            get { return (double)GetValue(ROIWidthProperty); }
            set { SetValue(ROIWidthProperty, value); }
        }

        public static readonly DependencyProperty ROIHeightProperty =
            DependencyProperty.Register(nameof(ROIHeight), typeof(double), typeof(ImageROIControl),
                new PropertyMetadata(50.0, OnROIPropertyChanged, CoerceROISize));

        public double ROIHeight
        {
            get { return (double)GetValue(ROIHeightProperty); }
            set { SetValue(ROIHeightProperty, value); }
        }

        // 只读的中心坐标属性 (使用 DependencyPropertyKey)
        private static readonly DependencyPropertyKey ROICenterXPropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(ROICenterX), typeof(double), typeof(ImageROIControl),
                new PropertyMetadata(0.0));

        public static readonly DependencyProperty ROICenterXProperty = ROICenterXPropertyKey.DependencyProperty;

        public double ROICenterX
        {
            get { return (double)GetValue(ROICenterXProperty); }
            private set { SetValue(ROICenterXPropertyKey, value); }
        }

        private static readonly DependencyPropertyKey ROICenterYPropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(ROICenterY), typeof(double), typeof(ImageROIControl),
                new PropertyMetadata(0.0));

        public static readonly DependencyProperty ROICenterYProperty = ROICenterYPropertyKey.DependencyProperty;

        public double ROICenterY
        {
            get { return (double)GetValue(ROICenterYProperty); }
            private set { SetValue(ROICenterYPropertyKey, value); }
        }

        public ImageROIControl()
        {
            InitializeComponent();
        }

        // 加载时初始化图片尺寸
        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            UpdateImageSize();
        }

        // 图片加载完成后获取像素尺寸
        private void DisplayImage_Loaded(object sender, RoutedEventArgs e)
        {
            if (DisplayImage.Source is BitmapSource bitmapSource)
            {
                _imagePixelWidth = bitmapSource.PixelWidth;
                _imagePixelHeight = bitmapSource.PixelHeight;
                UpdateImageSize();
                UpdateThumbFromROI();
            }
        }

        // 图片尺寸变化时（如缩放）更新ROI位置
        private void DisplayImage_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (!_isDragging) // 避免拖动时重复更新
            {
                UpdateThumbFromROI();
            }
        }

        // 图片源变化时重新获取像素尺寸
        private static void OnImageSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ImageROIControl)d;
            control.UpdateImageSize();
        }

        // 缩放因子变化时的回调
        private static void OnZoomFactorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ImageROIControl)d;
            control.UpdateImageSize();
            control.UpdateThumbFromROI();
        }

        private static object CoerceZoomFactor(DependencyObject d, object baseValue)
        {
            double value = (double)baseValue;
            // 限制缩放范围，避免图片过大或过小
            return Math.Max(0.1, Math.Min(10.0, value));
        }

        // ROI 属性变化时更新视觉元素和中心坐标
        private static void OnROIPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (ImageROIControl)d;
            control.UpdateThumbFromROI();
            control.UpdateCenterCoordinates();
        }

        // 限制ROI尺寸为非负，并可设置最小值（比如1像素）
        private static object CoerceROISize(DependencyObject d, object baseValue)
        {
            return Math.Max(1.0, (double)baseValue);
        }

        // 更新图片的显示尺寸（根据缩放因子和原始像素尺寸）
        private void UpdateImageSize()
        {
            if (DisplayImage != null && _imagePixelWidth > 0 && _imagePixelHeight > 0)
            {
                DisplayImage.Width = _imagePixelWidth * ZoomFactor;
                DisplayImage.Height = _imagePixelHeight * ZoomFactor;
            }
        }

        // 根据当前ROI像素坐标和缩放因子，更新Thumb在Canvas上的位置和大小
        private void UpdateThumbFromROI()
        {
            if (ROIThumb == null || DisplayImage == null) return;

            double canvasLeft = ROILeft * ZoomFactor;
            double canvasTop = ROITop * ZoomFactor;
            double canvasWidth = ROIWidth * ZoomFactor;
            double canvasHeight = ROIHeight * ZoomFactor;

            // 确保不超出图像边界（可选，根据需求决定是否强制执行）
            canvasLeft = Math.Max(0, Math.Min(canvasLeft, DisplayImage.Width - canvasWidth));
            canvasTop = Math.Max(0, Math.Min(canvasTop, DisplayImage.Height - canvasHeight));

            Canvas.SetLeft(ROIThumb, canvasLeft);
            Canvas.SetTop(ROIThumb, canvasTop);
            ROIThumb.Width = canvasWidth;
            ROIThumb.Height = canvasHeight;
        }

        // 计算并更新中心坐标只读属性
        private void UpdateCenterCoordinates()
        {
            double centerX = ROILeft + ROIWidth / 2;
            double centerY = ROITop + ROIHeight / 2;

            // 限制在图像范围内（可选）
            centerX = Math.Max(0, Math.Min(centerX, _imagePixelWidth));
            centerY = Math.Max(0, Math.Min(centerY, _imagePixelHeight));

            ROICenterX = centerX;
            ROICenterY = centerY;
        }

        // 鼠标滚轮缩放
        private void ScrollViewer_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control) // 按住Ctrl滚轮缩放
            {
                Point mousePos = e.GetPosition(MainCanvas);
                double oldZoom = ZoomFactor;
                double newZoom = oldZoom * (e.Delta > 0 ? 1.1 : 0.9);
                ZoomFactor = newZoom;

                // 可选：保持鼠标位置为中心的缩放效果（保持相对位置）
                // 这里为简单起见，仅改变缩放因子，不调整滚动偏移，实际应用中可增强
                e.Handled = true;
            }
        }

        // 拖动开始
        private void ROIThumb_DragStarted(object sender, DragStartedEventArgs e)
        {
            _isDragging = true;
        }

        // 拖动过程中
        private void ROIThumb_DragDelta(object sender, DragDeltaEventArgs e)
        {
            if (!_isDragging) return;

            double newLeft = Canvas.GetLeft(ROIThumb) + e.HorizontalChange;
            double newTop = Canvas.GetTop(ROIThumb) + e.VerticalChange;

            // 限制不能移出图像边界
            double maxLeft = DisplayImage.Width - ROIThumb.Width;
            double maxTop = DisplayImage.Height - ROIThumb.Height;
            newLeft = Math.Max(0, Math.Min(maxLeft, newLeft));
            newTop = Math.Max(0, Math.Min(maxTop, newTop));

            Canvas.SetLeft(ROIThumb, newLeft);
            Canvas.SetTop(ROIThumb, newTop);

            // 更新像素坐标 (注意转换)
            double newROILeft = newLeft / ZoomFactor;
            double newROITop = newTop / ZoomFactor;

            // 避免循环，暂时取消属性变更回调的影响（但因为我们直接设置值，会触发回调，不过不会产生问题）
            ROILeft = newROILeft;
            ROITop = newROITop;

            // 中心坐标会在属性回调中更新，但为了实时性，也可以在这里直接更新
            UpdateCenterCoordinates();
        }

        // 拖动结束
        private void ROIThumb_DragCompleted(object sender, DragCompletedEventArgs e)
        {
            _isDragging = false;
        }

        // 可选：当外部需要以编程方式更新ROI时，调用此方法强制同步
        public void RefreshROI()
        {
            UpdateThumbFromROI();
            UpdateCenterCoordinates();
        }
    }
}
