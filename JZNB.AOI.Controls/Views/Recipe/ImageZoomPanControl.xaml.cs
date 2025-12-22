using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace JZNB.AOI.Controls.Views.Recipe
{
    public partial class ImageZoomPanControl : UserControl
    {
        private Point _startMouse;
        private Point _startTranslate;
        private bool _isDragging;

        public ImageZoomPanControl()
        {
            InitializeComponent();

            // 事件
            PART_Image.MouseLeftButtonDown += Image_MouseLeftButtonDown;
            PART_Image.MouseLeftButtonUp += Image_MouseLeftButtonUp;
            PART_Image.MouseMove += Image_MouseMove;
            PART_Image.MouseRightButtonDown += PART_Image_MouseRightButtonDown;
            PART_Image.MouseWheel += Image_MouseWheel;
            SizeChanged += ImageZoomPanControl_SizeChanged;
        }
        DateTime _lastMouseRight;
        int mouseRightCount = 0;
        private void PART_Image_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (DateTime.Now - _lastMouseRight < TimeSpan.FromMilliseconds(1000))
            {
                mouseRightCount++;
            }
            else
            {
                mouseRightCount = 1;
            }
            _lastMouseRight = DateTime.Now;

            switch (mouseRightCount)
            {
                case 2:
                    PART_Scale.ScaleX = PART_Scale.ScaleY = 1.0;
                    PART_Translate.X = PART_Translate.Y = 0.0;
                    break;
            }

        }
        // 依赖属性定义
        public static readonly DependencyProperty ImageSourceProperty =
            DependencyProperty.Register(
                "ImageSource",
                typeof(ImageSource),
                typeof(ImageZoomPanControl),
                new PropertyMetadata(null, OnImageSourceChanged));

        public static readonly DependencyProperty ImageUriProperty =
            DependencyProperty.Register(
                "ImageUri",
                typeof(string),
                typeof(ImageZoomPanControl),
                new PropertyMetadata(null, OnImageUriChanged));

        public static readonly DependencyProperty StretchProperty =
            DependencyProperty.Register(
                "Stretch",
                typeof(Stretch),
                typeof(ImageZoomPanControl),
                new PropertyMetadata(Stretch.Uniform));


        // 是否显示十字线（DependencyProperty，便于绑定）
        public static readonly DependencyProperty IsCrosshairVisibleProperty =
            DependencyProperty.Register(nameof(IsCrosshairVisible), typeof(bool), typeof(ImageZoomPanControl),
                new PropertyMetadata(false, OnIsCrosshairVisibleChanged));



        // 属性包装器
        public ImageSource ImageSource
        {
            get => (ImageSource)GetValue(ImageSourceProperty);
            set => SetValue(ImageSourceProperty, value);
        }

        public string ImageUri
        {
            get => (string)GetValue(ImageUriProperty);
            set => SetValue(ImageUriProperty, value);
        }

        public Stretch Stretch
        {
            get => (Stretch)GetValue(StretchProperty);
            set => SetValue(StretchProperty, value);
        }

        // 属性变更回调
        private static void OnImageSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as ImageZoomPanControl;
            control?.OnImageSourceChanged(e.OldValue as ImageSource, e.NewValue as ImageSource);
        }

        protected virtual void OnImageSourceChanged(ImageSource oldValue, ImageSource newValue)
        {
            // 可以在这里添加额外的处理逻辑
            if (oldValue == newValue)
            {
                return;
            }

            PART_Image.Source = newValue;

            // 重置视图（适合起点）
            PART_Scale.ScaleX = PART_Scale.ScaleY = 1.0;
            PART_Translate.X = PART_Translate.Y = 0.0;
        }


        private static void OnImageUriChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as ImageZoomPanControl;
            control?.OnImageUriChanged(e.NewValue as string);
        }
        protected virtual void OnImageUriChanged(string newUri)
        {
            if (!string.IsNullOrEmpty(newUri))
            {
                // 从URI加载图片
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.UriSource = new Uri(newUri, UriKind.RelativeOrAbsolute);
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.EndInit();

                ImageSource = bitmap;
            }
            else
            {
                ImageSource = null;
            }
        }

        public bool IsCrosshairVisible
        {
            get => (bool)GetValue(IsCrosshairVisibleProperty);
            set => SetValue(IsCrosshairVisibleProperty, value);
        }

        private static void OnIsCrosshairVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ImageZoomPanControl ctl)
            {
                ctl.UpdateCrosshairVisibility();
            }
        }

        private void UpdateCrosshairVisibility()
        {
            var vis = IsCrosshairVisible ? Visibility.Visible : Visibility.Collapsed;
            PART_HLine.Visibility = vis;
            PART_VLine.Visibility = vis;
        }

        // 加载图片（文件路径）
        public void LoadImage(string path)
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();

            PART_Image.Source = bmp;

            // 重置视图（适合起点）
            PART_Scale.ScaleX = PART_Scale.ScaleY = 1.0;
            PART_Translate.X = PART_Translate.Y = 0.0;
        }

        // 获取十字线中心在图像上的像素坐标（如果没有图像返回 null）
        // 返回值为 System.Windows.Point，X/Y 表示像素坐标（小数），左上为 (0,0)
        public Point? GetCrosshairImagePixel()
        {
            var src = PART_Image.Source as BitmapSource;
            if (src == null) return null;

            // 控件中心点（相对于控件）
            var center = new Point(ActualWidth / 2.0, ActualHeight / 2.0);

            // 使用 RenderTransform 的逆来把控件坐标映射到图像本地坐标（WPF 单位）
            var transform = PART_Image.RenderTransform as Transform;
            if (transform == null) return null;

            var inverse = transform.Inverse;
            if (inverse == null) return null;

            // 因为 Image 横纵对齐和 Margin 已设为 Left/Top/0，控件坐标可以直接用于逆变换
            var imgLocal = inverse.Transform(center);

            // 将 WPF 单位 (1/96 inch) 转为像素：pixel = local * (DPI / 96)
            double px = imgLocal.X * (src.DpiX / 96.0);
            double py = imgLocal.Y * (src.DpiY / 96.0);

            return new Point(px, py);
        }

        // 鼠标左键按下：开始拖动
        private void Image_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _isDragging = true;
            _startMouse = e.GetPosition(this);
            _startTranslate = new Point(PART_Translate.X, PART_Translate.Y);
            PART_Image.CaptureMouse();
            e.Handled = true;
        }

        private void Image_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDragging)
            {
                _isDragging = false;
                PART_Image.ReleaseMouseCapture();
                e.Handled = true;
            }
        }

        private void Image_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDragging) return;

            var pos = e.GetPosition(this);
            var delta = pos - _startMouse;
            PART_Translate.X = _startTranslate.X + delta.X;
            PART_Translate.Y = _startTranslate.Y + delta.Y;
        }

        // 滚轮缩放（以鼠标位置为缩放中心）
        private void Image_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            const double zoomFactor = 1.15;
            double zoom = e.Delta > 0 ? zoomFactor : 1.0 / zoomFactor;

            double oldScale = PART_Scale.ScaleX;
            double newScale = Math.Clamp(oldScale * zoom, 0.05, 50.0);

            // 缩放中心：鼠标位置（相对于控件）
            var mousePos = e.GetPosition(this);

            // 将鼠标位置转换到图像局部坐标（未缩放前）
            // local = inverse(oldTransform) * mousePos
            var oldTransform = new TransformGroup();
            oldTransform.Children.Add(new ScaleTransform(oldScale, oldScale));
            oldTransform.Children.Add(new TranslateTransform(PART_Translate.X, PART_Translate.Y));
            var invOld = oldTransform.Inverse;
            if (invOld == null) return;
            var localBefore = invOld.Transform(mousePos);

            // 更新缩放
            PART_Scale.ScaleX = PART_Scale.ScaleY = newScale;

            // 计算新的平移，使得 localBefore 在缩放后仍然映射到相同的屏幕位置 mousePos
            PART_Translate.X = mousePos.X - localBefore.X * newScale;
            PART_Translate.Y = mousePos.Y - localBefore.Y * newScale;
        }

        private void ResetScale()
        {
            PART_Scale.ScaleX = PART_Scale.ScaleY = 1.0;
            PART_Translate.X = PART_Translate.Y = 0.0;
        }

        // 控件大小变化时重绘十字线位置
        private void ImageZoomPanControl_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateCrosshairLines();
        }

        private void UpdateCrosshairLines()
        {
            double w = ActualWidth;
            double h = ActualHeight;
            // 水平线
            PART_HLine.X1 = 0;
            PART_HLine.X2 = w;
            PART_HLine.Y1 = PART_HLine.Y2 = h / 2.0;
            // 垂直线
            PART_VLine.Y1 = 0;
            PART_VLine.Y2 = h;
            PART_VLine.X1 = PART_VLine.X2 = w / 2.0;

            // 确保 overlay 覆盖
            Canvas.SetLeft(PART_HLine, 0);
            Canvas.SetTop(PART_HLine, 0);
            Canvas.SetLeft(PART_VLine, 0);
            Canvas.SetTop(PART_VLine, 0);
        }
    }
}