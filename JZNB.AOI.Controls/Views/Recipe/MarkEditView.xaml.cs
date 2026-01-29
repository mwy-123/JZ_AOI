using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace JZNB.AOI.Controls.Views.Recipe
{
    /// <summary>
    /// ImageWithRectanglesControl.xaml 的交互逻辑
    /// </summary>
    public partial class MarkEditView : UserControl, INotifyPropertyChanged
    {
        #region 依赖属性

        public static readonly DependencyProperty ImageSourceProperty =
            DependencyProperty.Register("ImageSource", typeof(ImageSource), typeof(MarkEditView),
                new PropertyMetadata(null, OnImageSourceChanged));

        public static readonly DependencyProperty RectanglesProperty =
            DependencyProperty.Register("Rectangles", typeof(ObservableCollection<ImageRectangle>),
                typeof(MarkEditView),
                new PropertyMetadata(null, OnRectanglesChanged));

        public static readonly DependencyProperty CurrentScaleProperty =
            DependencyProperty.Register("CurrentScale", typeof(double), typeof(MarkEditView),
                new PropertyMetadata(1.0, OnCurrentScaleChanged));

        public static readonly DependencyProperty ImagePositionProperty =
            DependencyProperty.Register("ImagePosition", typeof(Point), typeof(MarkEditView),
                new PropertyMetadata(new Point(0, 0)));

        public static readonly DependencyProperty SelectedRectProperty =
            DependencyProperty.Register("SelectedRect", typeof(ImageRectangle), typeof(MarkEditView),
                new PropertyMetadata(null, OnSelectedRectChanged));
        #endregion

        #region 公共属性

        public ImageSource ImageSource
        {
            get => (ImageSource)GetValue(ImageSourceProperty);
            set => SetValue(ImageSourceProperty, value);
        }
        public ImageRectangle SelectedRect
        {
            get => (ImageRectangle)GetValue(SelectedRectProperty);
            set => SetValue(SelectedRectProperty, value);
        }
        public ObservableCollection<ImageRectangle> Rectangles
        {
            get => (ObservableCollection<ImageRectangle>)GetValue(RectanglesProperty);
            set => SetValue(RectanglesProperty, value);
        }

        public double CurrentScale
        {
            get => (double)GetValue(CurrentScaleProperty);
            set => SetValue(CurrentScaleProperty, value);
        }

        public Point ImagePosition
        {
            get => (Point)GetValue(ImagePositionProperty);
            set => SetValue(ImagePositionProperty, value);
        }

        #endregion

        #region 私有字段

        // 图像拖拽相关
        private Point _imageDragStart;
        private bool _isDraggingImage;
        private Point _imageStartPosition;

        // 矩形拖拽相关
        private bool _isDraggingRect;
        private ImageRectangle _draggingRect;
        private Point _rectDragStart;
        private Point _rectStartPosition;

        // 矩形可视化对象管理
        private Dictionary<ImageRectangle, Rectangle> _rectVisuals;

        // 缩放控制
        private const double MinScale = 0.1;
        private const double MaxScale = 10.0;
        private bool _debugMode = false;

        #endregion

        #region 事件

        public event PropertyChangedEventHandler PropertyChanged;
        public event EventHandler<Point> MousePixelPositionChanged;
        public event EventHandler<ImageRectangle> RectanglePositionChanged;
        public event EventHandler<Point> ImagePositionChanged;

        #endregion

        public MarkEditView()
        {
            InitializeComponent();
            InitializeControl();
        }

        private void InitializeControl()
        {
            _rectVisuals = new Dictionary<ImageRectangle, Rectangle>();
            Rectangles = new ObservableCollection<ImageRectangle>();
            Rectangles.CollectionChanged += Rectangles_CollectionChanged;

            // 初始变换设置
            ImageScaleTransform.ScaleX = 1.0;
            ImageScaleTransform.ScaleY = 1.0;
            ImageTranslateTransform.X = 0;
            ImageTranslateTransform.Y = 0;

            // 设置图像容器的光标
            ImageContainer.Cursor = Cursors.Hand;

            Loaded += (s, e) => UpdateAllRectangles();
        }

        #region 依赖属性回调

        private static void OnImageSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is MarkEditView control)
            {
                control.OnImageSourceChanged(e.NewValue as ImageSource);
            }
        }
        private static void OnSelectedRectChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is MarkEditView control)
            {
                if(e.NewValue != e.OldValue)
                {
                    control.OnSelectedRectChanged(e.NewValue as ImageRectangle);
                }
            }
        }
        private static void OnRectanglesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is MarkEditView control)
            {
                var oldCollection = e.OldValue as ObservableCollection<ImageRectangle>;
                var newCollection = e.NewValue as ObservableCollection<ImageRectangle>;

                if (oldCollection != null)
                {
                    oldCollection.CollectionChanged -= control.Rectangles_CollectionChanged;
                }

                if (newCollection != null)
                {
                    newCollection.CollectionChanged += control.Rectangles_CollectionChanged;
                    control.UpdateAllRectangles();
                }
            }
        }

        private static void OnCurrentScaleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is MarkEditView control)
            {
                control.ApplyScale((double)e.NewValue);
            }
        }

        #endregion

        #region 图像处理

        private void OnImageSourceChanged(ImageSource newImage)
        {
            if (newImage == null)
            {
                MainImage.Source = null;
                return;
            }

            MainImage.Source = newImage;
            ResetView();
        }
        
        private void OnSelectedRectChanged(ImageRectangle newRect)
        {
            SelectedRectangle.Stroke = Brushes.SkyBlue;
            if (newRect != null)
            {
                var rectVisual = _rectVisuals[newRect];
                SelectedRectangle = rectVisual;
                SelectedRectangle.Stroke = Brushes.Red;
            }

        }
        public void ResetView()
        {
            CurrentScale = 1.0;
            ImagePosition = new Point(0, 0);
            ImageScaleTransform.ScaleX = 1.0;
            ImageScaleTransform.ScaleY = 1.0;
            ImageTranslateTransform.X = 0;
            ImageTranslateTransform.Y = 0;

            MainScrollViewer.ScrollToHorizontalOffset(0);
            MainScrollViewer.ScrollToVerticalOffset(0);

            UpdateAllRectangles();

            ShowStatus("视图已重置");
        }

        private void ApplyScale(double newScale)
        {
            if (ImageSource == null) return;

            // 限制缩放范围
            newScale = Math.Max(MinScale, Math.Min(MaxScale, newScale));
            var oldScale = CurrentScale;

            // 以鼠标位置为中心缩放
            var mousePos = Mouse.GetPosition(ImageContainer);

            // 计算缩放比例
            var scaleRatio = newScale / oldScale;

            // 计算新的图像位置，保持鼠标点相对位置不变
            var newImageX = (ImageTranslateTransform.X - mousePos.X) * scaleRatio + mousePos.X;
            var newImageY = (ImageTranslateTransform.Y - mousePos.Y) * scaleRatio + mousePos.Y;

            // 应用变换
            CurrentScale = newScale;
            ImageScaleTransform.ScaleX = newScale;
            ImageScaleTransform.ScaleY = newScale;
            ImageTranslateTransform.X = newImageX;
            ImageTranslateTransform.Y = newImageY;
            ImagePosition = new Point(newImageX, newImageY);

            // 更新矩形显示
            UpdateAllRectangles();

            // 触发属性变化事件
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentScale)));
            ImagePositionChanged?.Invoke(this, ImagePosition);

            ShowStatus($"缩放: {newScale:F2}x");
        }

        #endregion

        #region 矩形管理

        private void Rectangles_CollectionChanged(object sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                switch (e.Action)
                {
                    case System.Collections.Specialized.NotifyCollectionChangedAction.Add:
                        foreach (ImageRectangle rect in e.NewItems)
                        {
                            AddRectangleVisual(rect);
                        }
                        break;

                    case System.Collections.Specialized.NotifyCollectionChangedAction.Remove:
                        foreach (ImageRectangle rect in e.OldItems)
                        {
                            RemoveRectangleVisual(rect);
                        }
                        break;

                    case System.Collections.Specialized.NotifyCollectionChangedAction.Reset:
                        ClearAllRectangles();
                        break;

                    case System.Collections.Specialized.NotifyCollectionChangedAction.Replace:
                    case System.Collections.Specialized.NotifyCollectionChangedAction.Move:
                        ClearAllRectangles();
                        UpdateAllRectangles();
                        break;
                }
            });
        }

        private void UpdateAllRectangles()
        {
            if (Rectangles == null) return;

            foreach (var rect in Rectangles)
            {
                if (!_rectVisuals.ContainsKey(rect))
                {
                    AddRectangleVisual(rect);
                }
                else
                {
                    UpdateRectangleDisplay(rect);
                }
            }
        }

        private void AddRectangleVisual(ImageRectangle imageRect)
        {
            if (_rectVisuals.ContainsKey(imageRect)) return;

            var rectangle = new Rectangle
            {
                Name = imageRect.Name,
                Tag = imageRect,
                Stroke = Brushes.SkyBlue,
                StrokeThickness = Math.Max(1, 2 / CurrentScale),
                Fill = Brushes.Transparent,
                Cursor = Cursors.SizeAll,
                ToolTip = imageRect.Name,
                Opacity = 1
            };

            // 绑定属性变化
            imageRect.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(ImageRectangle.X) ||
                    e.PropertyName == nameof(ImageRectangle.Y) ||
                    e.PropertyName == nameof(ImageRectangle.Width) ||
                    e.PropertyName == nameof(ImageRectangle.Height))
                {
                    UpdateRectangleDisplay(imageRect);
                }
            };

            // 设置拖拽事件
            rectangle.MouseLeftButtonDown += Rectangle_MouseLeftButtonDown;
            rectangle.MouseMove += Rectangle_MouseMove;
            rectangle.MouseLeftButtonUp += Rectangle_MouseLeftButtonUp;
            rectangle.MouseLeave += Rectangle_MouseLeave;

            _rectVisuals[imageRect] = rectangle;
            RectanglesCanvas.Children.Add(rectangle);

            UpdateRectangleDisplay(imageRect);

            ShowStatus($"添加矩形: {imageRect.Name}");
        }

        private void RemoveRectangleVisual(ImageRectangle imageRect)
        {
            if (_rectVisuals.TryGetValue(imageRect, out var rectangle))
            {
                RectanglesCanvas.Children.Remove(rectangle);
                _rectVisuals.Remove(imageRect);
            }
        }

        private void ClearAllRectangles()
        {
            foreach (var rect in _rectVisuals.Values)
            {
                RectanglesCanvas.Children.Remove(rect);
            }
            _rectVisuals.Clear();
        }

        private void UpdateRectangleDisplay(ImageRectangle imageRect)
        {
            if (!_rectVisuals.TryGetValue(imageRect, out var rectangle)) return;

            // 关键：矩形位置计算
            // 对于在图像上的矩形，需要考虑图像的缩放和位移
            if (imageRect.IsOnImage)
            {
                // 将图像像素坐标转换为屏幕坐标
                var screenX = imageRect.X * CurrentScale + ImageTranslateTransform.X;
                var screenY = imageRect.Y * CurrentScale + ImageTranslateTransform.Y;
                var screenWidth = imageRect.Width * CurrentScale;
                var screenHeight = imageRect.Height * CurrentScale;

                Canvas.SetLeft(rectangle, screenX);
                Canvas.SetTop(rectangle, screenY);
                rectangle.Width = screenWidth;
                rectangle.Height = screenHeight;
            }
            else
            {
                // 不在图像上的矩形：直接使用屏幕坐标
                Canvas.SetLeft(rectangle, imageRect.X);
                Canvas.SetTop(rectangle, imageRect.Y);
                rectangle.Width = imageRect.Width;
                rectangle.Height = imageRect.Height;
            }

            // 调整线宽（根据缩放比例）
            rectangle.StrokeThickness = Math.Max(0.5, 2 / CurrentScale);
        }

        #endregion

        #region 鼠标事件处理 - 缩放

        private void MainScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control && ImageSource != null)
            {
                // Ctrl+滚轮缩放
                var zoomFactor = e.Delta > 0 ? 1.1 : 0.9;
                var newScale = CurrentScale * zoomFactor;
                ApplyScale(newScale);
                e.Handled = true;
            }
        }

        #endregion

        #region 图像拖拽处理 - 关键修复部分

        private void ImageContainer_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // 只在图像上点击时开始拖拽图像（确保没有在拖拽矩形）
            if (ImageSource != null && !_isDraggingRect)
            {
                // 检查点击位置是否在矩形上
                var hitTestResult = VisualTreeHelper.HitTest(RectanglesCanvas, e.GetPosition(RectanglesCanvas));
                if (hitTestResult != null && hitTestResult.VisualHit is Rectangle)
                {
                    // 点击在矩形上，让矩形处理拖拽
                    return;
                }

                // 开始拖拽图像
                _imageDragStart = e.GetPosition(this);  // 使用控件坐标系
                _imageStartPosition = new Point(ImageTranslateTransform.X, ImageTranslateTransform.Y);
                _isDraggingImage = true;

                // 捕获鼠标到图像容器
                ImageContainer.CaptureMouse();
                ImageContainer.Cursor = Cursors.ScrollAll;

                e.Handled = true;

                ShowStatus("开始拖拽图像");
            }
        }

        private void ImageContainer_MouseMove(object sender, MouseEventArgs e)
        {
            // 更新鼠标位置信息（无论是否拖拽）
            UpdateMousePosition(e);

            // 拖拽图像
            if (_isDraggingImage && e.LeftButton == MouseButtonState.Pressed)
            {
                var currentPos = e.GetPosition(this);
                var delta = currentPos - _imageDragStart;

                // 更新图像位置
                var newX = _imageStartPosition.X + delta.X;
                var newY = _imageStartPosition.Y + delta.Y;

                ImageTranslateTransform.X = newX;
                ImageTranslateTransform.Y = newY;
                ImagePosition = new Point(newX, newY);

                // 更新在图像上的矩形显示
                UpdateRectanglesOnImage();

                // 触发事件
                ImagePositionChanged?.Invoke(this, ImagePosition);

                e.Handled = true;
            }
        }

        private void ImageContainer_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDraggingImage)
            {
                _isDraggingImage = false;
                ImageContainer.ReleaseMouseCapture();
                ImageContainer.Cursor = Cursors.Hand;

                ShowStatus($"图像拖拽完成，位置: ({ImageTranslateTransform.X:F0}, {ImageTranslateTransform.Y:F0})");
            }
        }

        private void ImageContainer_MouseLeave(object sender, MouseEventArgs e)
        {
            // 鼠标离开图像容器时，如果正在拖拽图像，结束拖拽
            if (_isDraggingImage)
            {
                _isDraggingImage = false;
                ImageContainer.ReleaseMouseCapture();
                ImageContainer.Cursor = Cursors.Hand;
            }
        }

        private void UpdateMousePosition(MouseEventArgs e)
        {
            if (ImageSource is BitmapSource bitmap)
            {
                var mousePos = e.GetPosition(MainImage);

                // 转换为图像像素坐标
                var pixelX = mousePos.X / CurrentScale;
                var pixelY = mousePos.Y / CurrentScale;

                // 检查是否在图像范围内
                var isInImage = pixelX >= 0 && pixelX < bitmap.PixelWidth &&
                               pixelY >= 0 && pixelY < bitmap.PixelHeight;

                if (isInImage)
                {
                    MousePixelPositionChanged?.Invoke(this, new Point(pixelX, pixelY));

                    if (_debugMode)
                    {
                        DebugOverlay.Visibility = Visibility.Visible;
                        DebugText.Text = $"鼠标图像坐标: ({pixelX:F0}, {pixelY:F0})\n" +
                                        $"缩放: {CurrentScale:F2}x\n" +
                                        $"图像位置: ({ImageTranslateTransform.X:F0}, {ImageTranslateTransform.Y:F0})\n" +
                                        $"矩形数量: {Rectangles?.Count ?? 0}";
                    }
                }
            }
        }

        #endregion

        private Rectangle _selectedRectangle;
        public Rectangle SelectedRectangle
        {
            get => _selectedRectangle;
            set
            {
                if(value!= _selectedRectangle)
                {
                    _selectedRectangle = value;
                    OnPropertyChanged(nameof(SelectedRectangle));
                    var imageRect = Rectangles.Where(r =>r.Name == _selectedRectangle.Name).FirstOrDefault();
                    if(imageRect != null && imageRect != SelectedRect)
                    {
                        SelectedRect = imageRect;
                    }
                }
            }
        }
        #region 矩形拖拽处理

        private void Rectangle_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Rectangle rectangle && rectangle.Tag is ImageRectangle imageRect)
            {
                if(SelectedRectangle != null)
                {
                    SelectedRectangle.Stroke = Brushes.SkyBlue;
                }
                SelectedRectangle = rectangle;
                SelectedRectangle.Stroke = Brushes.Red;
                // 开始拖拽矩形
                _isDraggingRect = true;
                _draggingRect = imageRect;
                _rectDragStart = e.GetPosition(RectanglesCanvas);
                _rectStartPosition = new Point(imageRect.X, imageRect.Y);

                rectangle.CaptureMouse();
                rectangle.Cursor = Cursors.SizeAll;

                e.Handled = true;

                ShowStatus($"开始拖拽矩形: {imageRect.Name}");
            }
        }

        private void Rectangle_MouseMove(object sender, MouseEventArgs e)
        {
            // 更新鼠标位置（即使不在拖拽状态）
            UpdateMousePosition(e);

            if (_isDraggingRect && e.LeftButton == MouseButtonState.Pressed && _draggingRect != null)
            {
                var currentPos = e.GetPosition(RectanglesCanvas);
                var delta = currentPos - _rectDragStart;

                if (_draggingRect.IsOnImage)
                {
                    // 在图像上的矩形：移动的是图像像素坐标
                    // 将屏幕坐标变化转换为图像像素坐标变化
                    var pixelDeltaX = delta.X / CurrentScale;
                    var pixelDeltaY = delta.Y / CurrentScale;

                    _draggingRect.X = _rectStartPosition.X + pixelDeltaX;
                    _draggingRect.Y = _rectStartPosition.Y + pixelDeltaY;
                }
                else
                {
                    // 不在图像上的矩形：直接移动屏幕坐标
                    _draggingRect.X = _rectStartPosition.X + delta.X;
                    _draggingRect.Y = _rectStartPosition.Y + delta.Y;
                }

                // 更新显示
                UpdateRectangleDisplay(_draggingRect);

                // 触发事件
                RectanglePositionChanged?.Invoke(this, _draggingRect);

                e.Handled = true;
            }
        }

        private void Rectangle_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDraggingRect)
            {
                _isDraggingRect = false;
                _draggingRect = null;

                if (sender is Rectangle rectangle)
                {
                    rectangle.ReleaseMouseCapture();
                    rectangle.Cursor = Cursors.SizeAll;
                }

                ShowStatus("矩形拖拽完成");
            }
        }

        private void Rectangle_MouseLeave(object sender, MouseEventArgs e)
        {
            // 鼠标离开矩形时，如果正在拖拽，结束拖拽
            if (_isDraggingRect && sender is Rectangle rectangle)
            {
                _isDraggingRect = false;
                rectangle.ReleaseMouseCapture();
                _draggingRect = null;
            }
        }

        #endregion

        #region 辅助方法

        private void UpdateRectanglesOnImage()
        {
            foreach (var kvp in _rectVisuals)
            {
                if (kvp.Key.IsOnImage)
                {
                    UpdateRectangleDisplay(kvp.Key);
                }
            }
        }

        private void ContentGrid_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            // 确保Canvas大小与Grid一致
            RectanglesCanvas.Width = ContentGrid.ActualWidth;
            RectanglesCanvas.Height = ContentGrid.ActualHeight;
        }

        private void ShowStatus(string message)
        {
            // 在调试模式下显示状态
            if (_debugMode)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
            }
        }

        #endregion

        #region 公共API

        /// <summary>
        /// 获取鼠标当前位置在图像上的像素坐标
        /// </summary>
        public Point GetMousePixelPosition()
        {
            var mousePos = Mouse.GetPosition(MainImage);
            return new Point(
                mousePos.X / CurrentScale,
                mousePos.Y / CurrentScale);
        }

        /// <summary>
        /// 获取指定点在图像上的像素坐标
        /// </summary>
        public Point GetPixelPosition(Point screenPoint)
        {
            var relativePoint = MainScrollViewer.TranslatePoint(screenPoint, MainImage);
            return new Point(
                relativePoint.X / CurrentScale,
                relativePoint.Y / CurrentScale);
        }

        /// <summary>
        /// 获取所有在图像上的矩形的像素坐标
        /// </summary>
        public List<ImageRectangle> GetRectanglesInImageCoordinates()
        {
            return Rectangles?.Where(r => r.IsOnImage).ToList() ?? new List<ImageRectangle>();
        }

        /// <summary>
        /// 添加一个矩形
        /// </summary>
        public void AddRectangle(ImageRectangle rect, bool isOnImage = true)
        {
            if (Rectangles == null)
                Rectangles = new ObservableCollection<ImageRectangle>();

            rect.IsOnImage = isOnImage;
            Rectangles.Add(rect);
        }

        /// <summary>
        /// 清除所有矩形
        /// </summary>
        public void ClearRectangles()
        {
            Rectangles?.Clear();
        }

        /// <summary>
        /// 设置缩放比例
        /// </summary>
        public void SetScale(double scale)
        {
            ApplyScale(scale);
        }

        /// <summary>
        /// 设置图像位置
        /// </summary>
        public void SetImagePosition(Point position)
        {
            ImageTranslateTransform.X = position.X;
            ImageTranslateTransform.Y = position.Y;
            ImagePosition = position;
            UpdateRectanglesOnImage();

            ImagePositionChanged?.Invoke(this, position);
        }

        /// <summary>
        /// 检查点是否在图像范围内
        /// </summary>
        public bool IsPointInImage(Point pixelPoint)
        {
            if (ImageSource is BitmapSource bitmap)
            {
                return pixelPoint.X >= 0 && pixelPoint.X < bitmap.PixelWidth &&
                       pixelPoint.Y >= 0 && pixelPoint.Y < bitmap.PixelHeight;
            }
            return false;
        }

        /// <summary>
        /// 获取图像尺寸
        /// </summary>
        public Size GetImageSize()
        {
            if (ImageSource is BitmapSource bitmap)
            {
                return new Size(bitmap.PixelWidth, bitmap.PixelHeight);
            }
            return Size.Empty;
        }

        /// <summary>
        /// 获取矩形在屏幕上的显示位置
        /// </summary>
        public Rect GetRectangleDisplayBounds(ImageRectangle rect)
        {
            if (rect.IsOnImage)
            {
                var screenX = rect.X * CurrentScale + ImageTranslateTransform.X;
                var screenY = rect.Y * CurrentScale + ImageTranslateTransform.Y;
                var screenWidth = rect.Width * CurrentScale;
                var screenHeight = rect.Height * CurrentScale;
                return new Rect(screenX, screenY, screenWidth, screenHeight);
            }
            else
            {
                return new Rect(rect.X, rect.Y, rect.Width, rect.Height);
            }
        }

        /// <summary>
        /// 启用/禁用调试模式
        /// </summary>
        public void SetDebugMode(bool enabled)
        {
            _debugMode = enabled;
            DebugOverlay.Visibility = enabled ? Visibility.Visible : Visibility.Collapsed;
        }

        /// <summary>
        /// 获取当前图像变换信息
        /// </summary>
        public string GetTransformInfo()
        {
            return $"缩放: {CurrentScale:F2}x, 位置: ({ImageTranslateTransform.X:F0}, {ImageTranslateTransform.Y:F0})";
        }

        /// <summary>
        /// 测试图像拖拽功能
        /// </summary>
        public bool TestImageDrag()
        {
            try
            {
                var originalPosition = ImagePosition;
                var testPosition = new Point(originalPosition.X + 50, originalPosition.Y + 50);

                SetImagePosition(testPosition);

                var success = Math.Abs(ImagePosition.X - testPosition.X) < 0.01 &&
                             Math.Abs(ImagePosition.Y - testPosition.Y) < 0.01;

                // 恢复原位置
                SetImagePosition(originalPosition);

                return success;
            }
            catch
            {
                return false;
            }
        }

        #endregion

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private void RectanglesCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // 获取鼠标位置
            var point = e.GetPosition(this);

            // 检查是否点击在上层画布的实际内容上
            var hitResult = RectanglesCanvas.InputHitTest(point);

            // 如果点击的是透明区域或没有内容，让事件继续传递
            if (hitResult == null || hitResult == RectanglesCanvas)
            {
                e.Handled = false; // 允许事件传递
                ImageContainer_MouseLeftButtonDown(sender, e);
            }
            else
            {
                // 点击到了上层画布的内容，处理事件
                // e.Handled = true; // 阻止事件传递
            }
        }
    }
    public class ImageRectangle : INotifyPropertyChanged
    {
        private double _x;
        private double _y;
        private double _width;
        private double _height;
        private string _name;
        private bool _isOnImage = true;

        public double X
        {
            get => _x;
            set
            {
                if (_x != value)
                {
                    _x = value;
                    OnPropertyChanged(nameof(X));
                }
            }
        }

        public double Y
        {
            get => _y;
            set
            {
                if (_y != value)
                {
                    _y = value;
                    OnPropertyChanged(nameof(Y));
                }
            }
        }

        public double Width
        {
            get => _width;
            set
            {
                if (_width != value)
                {
                    _width = value;
                    OnPropertyChanged(nameof(Width));
                }
            }
        }

        public double Height
        {
            get => _height;
            set
            {
                if (_height != value)
                {
                    _height = value;
                    OnPropertyChanged(nameof(Height));
                }
            }
        }

        public string Name
        {
            get => _name;
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged(nameof(Name));
                }
            }
        }

        public bool IsOnImage
        {
            get => _isOnImage;
            set
            {
                if (_isOnImage != value)
                {
                    _isOnImage = value;
                    OnPropertyChanged(nameof(IsOnImage));
                }
            }
        }

        public ImageRectangle(double x, double y, double width, double height, string name = null)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Name = name ?? $"Rect_{Guid.NewGuid():N}".Substring(0, 8);
        }

        public Point Center => new Point(X + Width / 2, Y + Height / 2);

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public override string ToString()
        {
            return $"{Name}: [{X:F1}, {Y:F1}, {Width:F1}, {Height:F1}]";
        }
    }
}
