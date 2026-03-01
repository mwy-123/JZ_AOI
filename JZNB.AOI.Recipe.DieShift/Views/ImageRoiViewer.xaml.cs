using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Model.Recipe;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace JZNB.AOI.Recipe.DieShiftModule.Views
{
    public partial class ImageRoiViewer : UserControl
    {
        private ScaleTransform _scale = new ScaleTransform(1, 1);
        private TranslateTransform _translate = new TranslateTransform(0, 0);
        private TransformGroup _transformGroup = new TransformGroup();

        // Drag state for image panning
        private bool _isPanning;
        private Point _panStart;

        // Drag state for rectangles
        private bool _isDraggingRect;
        private ImageRect _draggingRectModel;
        private Shape _draggingShape;
        private Point _lastMouseImagePoint; // in image pixel space

        // DPI scale (image pixels -> WPF DIU)
        private double _imageDpiScaleX = 1.0;
        private double _imageDpiScaleY = 1.0;

        public static readonly DependencyProperty SourceImageProperty =
            DependencyProperty.Register(nameof(SourceImage), typeof(BitmapImage), typeof(ImageRoiViewer),
                new FrameworkPropertyMetadata(null, OnSourceImageChanged));

        public static readonly DependencyProperty RectanglesProperty =
            DependencyProperty.Register(nameof(Rectangles), typeof(ObservableCollection<ImageRect>), typeof(ImageRoiViewer),
                new FrameworkPropertyMetadata(null, OnRectanglesChanged));

        public BitmapImage SourceImage
        {
            get => (BitmapImage)GetValue(SourceImageProperty);
            set => SetValue(SourceImageProperty, value);
        }

        public ObservableCollection<ImageRect> Rectangles
        {
            get => (ObservableCollection<ImageRect>)GetValue(RectanglesProperty);
            set => SetValue(RectanglesProperty, value);
        }

        public ImageRoiViewer()
        {
            InitializeComponent();

            _transformGroup.Children.Add(_scale);
            _transformGroup.Children.Add(_translate);
            // 使用 RenderTransform（不会触发布局），并在坐标换算上做 DPI 修正
            ImageContainer.RenderTransform = _transformGroup;

            Loaded += (_, __) =>
            {
                // 延迟执行，确保控件已测量
                FitToScreen();
            };
        }

        private static void OnSourceImageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (ImageRoiViewer)d;
            ctl.ImageElement.Source = (BitmapImage)e.NewValue;

            // 更新 DPI 缩放因子并设置 Image/Canvas 大小为图片的自然 DIU 大小
            ctl.UpdateImageDpiScale();

            if (ctl.SourceImage != null)
            {
                double imageDiuWidth = ctl.SourceImage.PixelWidth * ctl._imageDpiScaleX;
                double imageDiuHeight = ctl.SourceImage.PixelHeight * ctl._imageDpiScaleY;

                // 将 Image 和 OverlayCanvas 的逻辑尺寸设置为图片自然尺寸（DIU）
                ctl.ImageElement.Width = imageDiuWidth;
                ctl.ImageElement.Height = imageDiuHeight;
                ctl.OverlayCanvas.Width = imageDiuWidth;
                ctl.OverlayCanvas.Height = imageDiuHeight;
            }
            else
            {
                ctl.ImageElement.Width = Double.NaN;
                ctl.ImageElement.Height = Double.NaN;
                ctl.OverlayCanvas.Width = Double.NaN;
                ctl.OverlayCanvas.Height = Double.NaN;
            }

            // 重新适配并更新 ROI
            ctl.FitToScreen();
            ctl.UpdateRectangles();
        }

        private void UpdateImageDpiScale()
        {
            if (SourceImage != null)
            {
                // WPF DIU 与像素的换算： DIU = pixels * (96 / DPI)
                _imageDpiScaleX = 96.0 / SourceImage.DpiX;
                _imageDpiScaleY = 96.0 / SourceImage.DpiY;
            }
            else
            {
                _imageDpiScaleX = _imageDpiScaleY = 1.0;
            }
        }

        private static void OnRectanglesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (ImageRoiViewer)d;
            if (e.OldValue is INotifyCollectionChanged oldCol) oldCol.CollectionChanged -= ctl.Rectangles_CollectionChanged;
            if (e.NewValue is INotifyCollectionChanged newCol) newCol.CollectionChanged += ctl.Rectangles_CollectionChanged;
            ctl.UpdateRectangles();
        }

        private void Rectangles_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e) => UpdateRectangles();

        // Fit image into control while preserving aspect ratio
        public void FitToScreen()
        {
            if (SourceImage == null || ImageContainer.ActualWidth == 0 || ImageContainer.ActualHeight == 0)
                return;

            // 图片在 WPF 内的自然尺寸（DIU）
            double imageDiuWidth = SourceImage.PixelWidth * _imageDpiScaleX;
            double imageDiuHeight = SourceImage.PixelHeight * _imageDpiScaleY;

            double scaleX = ImageContainer.ActualWidth / imageDiuWidth;
            double scaleY = ImageContainer.ActualHeight / imageDiuHeight;
            double s = Math.Min(scaleX, scaleY);

            _scale.ScaleX = s;
            _scale.ScaleY = s;

            double offsetX = (ImageContainer.ActualWidth - imageDiuWidth * s) / 2.0;
            double offsetY = (ImageContainer.ActualHeight - imageDiuHeight * s) / 2.0;

            _translate.X = offsetX;
            _translate.Y = offsetY;

            UpdateRectanglesPositions();
        }

        private void UpdateRectangles()
        {
            OverlayCanvas.Children.Clear();
            if (Rectangles == null || SourceImage == null) return;

            foreach (var r in Rectangles)
            {
                AddRectangleToCanvas(r);
            }
        }

        private void AddRectangleToCanvas(ImageRect rect)
        {
            var shape = new Rectangle
            {
                Width = rect.Width * _imageDpiScaleX,   // 将像素宽转换为 DIU
                Height = rect.Height * _imageDpiScaleY, // 将像素高转换为 DIU
                Stroke = new SolidColorBrush(Colors.Red),
                StrokeThickness = 2,
                Fill = Brushes.Transparent,
                Tag = rect,
                Cursor = Cursors.SizeAll
            };

            // 将模型像素坐标转换为 DIU 后设置位置
            Canvas.SetLeft(shape, rect.X * _imageDpiScaleX);
            Canvas.SetTop(shape, rect.Y * _imageDpiScaleY);

            // 鼠标交互
            shape.MouseLeftButtonDown += Rect_MouseLeftButtonDown;
            shape.MouseMove += Rect_MouseMove;
            shape.MouseLeftButtonUp += Rect_MouseLeftButtonUp;

            OverlayCanvas.Children.Add(shape);
        }

        private void Rect_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var shape = (Shape)sender;
            _draggingShape = shape;
            _draggingRectModel = shape.Tag as ImageRect;
            _isDraggingRect = true;

            // 捕获该 shape，这样鼠标移动事件会发送给该 shape（而不是容器）
            _draggingShape.CaptureMouse();

            // 记录鼠标在图片像素坐标空间的位置
            var posOnContainer = e.GetPosition(ImageContainer);
            _lastMouseImagePoint = ContainerPointToImagePoint(posOnContainer);

            e.Handled = true;
        }

        private void Rect_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDraggingRect || _draggingRectModel == null || _draggingShape == null) return;

            if (e.LeftButton == MouseButtonState.Pressed)
            {
                var posOnContainer = e.GetPosition(ImageContainer);
                var currentImagePt = ContainerPointToImagePoint(posOnContainer);
                var delta = currentImagePt - _lastMouseImagePoint;

                // 更新模型（图片像素坐标）
                _draggingRectModel.X += delta.X;
                _draggingRectModel.Y += delta.Y;

                // 限制在图片像素范围内
                _draggingRectModel.X = Math.Max(0, Math.Min(_draggingRectModel.X, SourceImage.PixelWidth - _draggingRectModel.Width));
                _draggingRectModel.Y = Math.Max(0, Math.Min(_draggingRectModel.Y, SourceImage.PixelHeight - _draggingRectModel.Height));

                // 更新显示（Canvas 使用 DIU）
                Canvas.SetLeft(_draggingShape, _draggingRectModel.X * _imageDpiScaleX);
                Canvas.SetTop(_draggingShape, _draggingRectModel.Y * _imageDpiScaleY);

                _lastMouseImagePoint = currentImagePt;
                e.Handled = true;
            }
        }

        private void Rect_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDraggingRect)
            {
                _isDraggingRect = false;
                _draggingRectModel = null;
                if (_draggingShape != null)
                {
                    _draggingShape.ReleaseMouseCapture();
                    _draggingShape = null;
                }
                e.Handled = true;
            }
        }

        private Point ContainerPointToImagePoint(Point containerPoint)
        {
            // containerPoint 是 ImageContainer 上的点（以 DIU 为单位）
            // 先减去平移（DIU），再除以渲染缩放得到图片在 DIU 内的坐标，然后把 DIU -> 像素
            double diuX = (containerPoint.X - _translate.X) / _scale.ScaleX;
            double diuY = (containerPoint.Y - _translate.Y) / _scale.ScaleY;

            double pixelX = diuX / _imageDpiScaleX;
            double pixelY = diuY / _imageDpiScaleY;

            return new Point(pixelX, pixelY);
        }

        private void UpdateRectanglesPositions()
        {
            foreach (var child in OverlayCanvas.Children)
            {
                if (child is Shape s && s.Tag is ImageRect roi)
                {
                    s.Width = roi.Width * _imageDpiScaleX;
                    s.Height = roi.Height * _imageDpiScaleY;
                    Canvas.SetLeft(s, roi.X * _imageDpiScaleX);
                    Canvas.SetTop(s, roi.Y * _imageDpiScaleY);
                }
            }
        }

        // 鼠标滚轮缩放（以鼠标为中心）
        private void ImageContainer_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (SourceImage == null) return;

            var pos = e.GetPosition(ImageContainer);

            double zoom = e.Delta > 0 ? 1.2 : 0.8;
            double newScale = _scale.ScaleX * zoom;
            newScale = Math.Max(0.1, Math.Min(10, newScale));

            // 在修改 scale 之前计算鼠标对应的图片像素点（ContainerPointToImagePoint 已返回像素）
            var beforeImagePt = ContainerPointToImagePoint(pos);

            _scale.ScaleX = newScale;
            _scale.ScaleY = newScale;

            // 修改后，计算该像素点在 DIU 中的新坐标，再调整平移使该像素点保持在鼠标位置
            double diuAfterX = beforeImagePt.X * _imageDpiScaleX * _scale.ScaleX;
            double diuAfterY = beforeImagePt.Y * _imageDpiScaleY * _scale.ScaleY;

            // 鼠标在容器 DIU 坐标
            double mouseDiuX = pos.X;
            double mouseDiuY = pos.Y;

            // 调整 translate，使 pixel 在鼠标位置不移动： newTranslate = mouse - diuAfter
            _translate.X = mouseDiuX - diuAfterX;
            _translate.Y = mouseDiuY - diuAfterY;

            e.Handled = true;
            UpdateRectanglesPositions();
        }

        private void ImageContainer_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                FitToScreen();
                return;
            }

            // Ctrl + 拖动 图片平移
            if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl))
            {
                _isPanning = true;
                _panStart = e.GetPosition(ImageContainer);
                ImageContainer.CaptureMouse();
                Mouse.OverrideCursor = Cursors.Hand;
                e.Handled = true;
            }
        }

        private void ImageContainer_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isPanning && e.LeftButton == MouseButtonState.Pressed)
            {
                var current = e.GetPosition(ImageContainer);
                var delta = current - _panStart;

                // delta 是 DIU 单位
                _translate.X += delta.X;
                _translate.Y += delta.Y;

                _panStart = current;
                e.Handled = true;
            }
        }

        private void ImageContainer_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isPanning)
            {
                _isPanning = false;
                ImageContainer.ReleaseMouseCapture();
                Mouse.OverrideCursor = null;
                e.Handled = true;
            }
        }

        // 公共方法：获取所有 ROI 中心（图片像素坐标）
        public List<Point> GetImagePixelCenters()
        {
            if (Rectangles == null) return new List<Point>();
            return Rectangles.Select(r => new Point(r.X + r.Width / 2.0, r.Y + r.Height / 2.0)).ToList();
        }
    }

    // 简单可通知属性模型，存放图片像素坐标（X,Y）与尺寸（像素）
    public class ImageRect : ObservableObject
    {
        public ImageRect() { }

        public ImageRect(double x, double y, double width, double height, string name = "")
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Name = name;
        }

        private double _x;
        public double X { get => _x; set => SetProperty(ref _x, value); }

        private double _y;
        public double Y { get => _y; set => SetProperty(ref _y, value); }

        private double _width;
        public double Width { get => _width; set => SetProperty(ref _width, value); }

        private double _height;
        public double Height { get => _height; set => SetProperty(ref _height, value); }

        private string _name;
        public string Name { get => _name; set => SetProperty(ref _name, value); }

        public Rect Bounds => new Rect(X, Y, Width, Height);

        public Point Center => new Point(X + Width / 2.0, Y + Height / 2.0);
    }
}
