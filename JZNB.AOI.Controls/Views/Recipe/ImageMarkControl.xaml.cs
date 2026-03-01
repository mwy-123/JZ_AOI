using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace JZNB.AOI.Controls.Views.Recipe
{
    // 单个标注项的 ViewModel（原始图像像素坐标系）
    public class MarkItem : INotifyPropertyChanged
    {
        public Guid Id { get; } = Guid.NewGuid();

        private double _x;
        public double PixelX { get => _x; set { if (_x != value) { _x = value; OnPropertyChanged(nameof(PixelX)); } } }

        private double _y;
        public double PixelY { get => _y; set { if (_y != value) { _y = value; OnPropertyChanged(nameof(PixelY)); } } }

        private double _w;
        public double PixelWidth { get => _w; set { if (_w != value) { _w = value; OnPropertyChanged(nameof(PixelWidth)); } } }

        private double _h;
        public double PixelHeight { get => _h; set { if (_h != value) { _h = value; OnPropertyChanged(nameof(PixelHeight)); } } }

        private bool _isSelected;
        public bool IsSelected { get => _isSelected; set { if (_isSelected != value) { _isSelected = value; OnPropertyChanged(nameof(IsSelected)); } } }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public partial class ImageMarkControl : UserControl
    {
        private Point _start;
        private Point _origin;
        private bool _isDraggingImage;

        // 映射：MarkItem -> Rectangle visual
        private readonly Dictionary<MarkItem, Rectangle> _visuals = new Dictionary<MarkItem, Rectangle>();
        private MarkItem? _activeItem;
        private Point _dragStartDisplay; // display coordinates
        private Point _dragStartItemDisplay;

        private readonly ScaleTransform _scaleTransform = new ScaleTransform(1, 1);

        public ImageMarkControl()
        {
            InitializeComponent();
            InitializeEvents();

            ImageGrid.LayoutTransform = _scaleTransform;
            SourceImage.SizeChanged += SourceImage_SizeChanged;

            // 初始化集合（如果宿主未绑定）
            if (Items == null)
                Items = new ObservableCollection<MarkItem>();

            Items.CollectionChanged += Items_CollectionChanged;
        }

        #region DependencyProperties / Commands

        // Items (Mvvm model collection of MarkItem) 可被宿主绑定
        public static readonly DependencyProperty ItemsProperty =
            DependencyProperty.Register(nameof(Items), typeof(ObservableCollection<MarkItem>), typeof(ImageMarkControl),
                new PropertyMetadata(null, OnItemsChanged));

        public ObservableCollection<MarkItem>? Items
        {
            get => (ObservableCollection<MarkItem>?)GetValue(ItemsProperty);
            set => SetValue(ItemsProperty, value);
        }

        private static void OnItemsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ImageMarkControl ctl)
            {
                if (e.OldValue is INotifyCollectionChanged oldc)
                    oldc.CollectionChanged -= ctl.Items_CollectionChanged;
                if (e.NewValue is ObservableCollection<MarkItem> newc)
                {
                    newc.CollectionChanged += ctl.Items_CollectionChanged;
                    // rebuild visuals to reflect new collection
                    ctl.RebuildAllVisuals();
                }
            }
        }

        // MarkRects 也以 ObservableCollection<Rect> 形式暴露（原始图像像素坐标）
        public static readonly DependencyProperty MarkRectsProperty =
            DependencyProperty.Register(nameof(MarkRects), typeof(ObservableCollection<Rect>), typeof(ImageMarkControl),
                new PropertyMetadata(null, OnMarkRectsChanged));

        public ObservableCollection<Rect>? MarkRects
        {
            get => (ObservableCollection<Rect>?)GetValue(MarkRectsProperty);
            set => SetValue(MarkRectsProperty, value);
        }

        private static void OnMarkRectsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ImageMarkControl ctl)
            {
                // 当宿主设置 MarkRects 时，把它同步到 Items（反向同步）
                if (e.NewValue is ObservableCollection<Rect> newRects)
                {
                    // replace Items with items represented by MarkRects
                    ctl.Items ??= new ObservableCollection<MarkItem>();
                    ctl.Items.Clear();
                    foreach (var r in newRects)
                    {
                        ctl.Items.Add(new MarkItem
                        {
                            PixelX = r.X,
                            PixelY = r.Y,
                            PixelWidth = r.Width,
                            PixelHeight = r.Height
                        });
                    }
                }
            }
        }

        // ICommand: 允许宿主绑定命令
        public static readonly DependencyProperty LoadImageCommandProperty =
            DependencyProperty.Register(nameof(LoadImageCommand), typeof(ICommand), typeof(ImageMarkControl), new PropertyMetadata(null));

        public ICommand? LoadImageCommand
        {
            get => (ICommand?)GetValue(LoadImageCommandProperty);
            set => SetValue(LoadImageCommandProperty, value);
        }

        public static readonly DependencyProperty AddMarkCommandProperty =
            DependencyProperty.Register(nameof(AddMarkCommand), typeof(ICommand), typeof(ImageMarkControl), new PropertyMetadata(null));

        public ICommand? AddMarkCommand
        {
            get => (ICommand?)GetValue(AddMarkCommandProperty);
            set => SetValue(AddMarkCommandProperty, value);
        }

        public static readonly DependencyProperty DeleteSelectedCommandProperty =
            DependencyProperty.Register(nameof(DeleteSelectedCommand), typeof(ICommand), typeof(ImageMarkControl), new PropertyMetadata(null));

        public ICommand? DeleteSelectedCommand
        {
            get => (ICommand?)GetValue(DeleteSelectedCommandProperty);
            set => SetValue(DeleteSelectedCommandProperty, value);
        }

        #endregion

        #region Public settings (像素单位)
        public static readonly DependencyProperty MarkPixelWidthProperty =
            DependencyProperty.Register(nameof(MarkPixelWidth), typeof(double), typeof(ImageMarkControl), new PropertyMetadata(100.0));

        public double MarkPixelWidth
        {
            get => (double)GetValue(MarkPixelWidthProperty);
            set => SetValue(MarkPixelWidthProperty, value);
        }

        public static readonly DependencyProperty MarkPixelHeightProperty =
            DependencyProperty.Register(nameof(MarkPixelHeight), typeof(double), typeof(ImageMarkControl), new PropertyMetadata(100.0));

        public double MarkPixelHeight
        {
            get => (double)GetValue(MarkPixelHeightProperty);
            set => SetValue(MarkPixelHeightProperty, value);
        }
        #endregion

        private void InitializeEvents()
        {
            ImageGrid.MouseLeftButtonDown += OnImageMouseLeftButtonDown;
            ImageGrid.MouseLeftButtonUp += OnImageMouseLeftButtonUp;
            ImageGrid.MouseMove += OnImageMouseMove;
            ImageGrid.PreviewMouseWheel += OnImageMouseWheel;

            // 支持 Delete 键删除选中项
            this.PreviewKeyDown += ImageMarkControl_PreviewKeyDown;
            this.LostKeyboardFocus += (s, e) => { /* 保持选择状态可按需处理 */ };
        }

        private void ImageMarkControl_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Delete)
            {
                // 优先调用宿主命令
                if (DeleteSelectedCommand != null && DeleteSelectedCommand.CanExecute(null))
                {
                    DeleteSelectedCommand.Execute(null);
                }
                else
                {
                    // 本地删除选中项
                    var selected = Items?.Where(i => i.IsSelected).ToList();
                    if (selected != null && selected.Count > 0)
                    {
                        foreach (var it in selected) Items.Remove(it);
                        e.Handled = true;
                        UpdateMarkRectsFromItems();
                        RebuildAllVisuals();
                    }
                }
            }
        }

        #region Image loading / add mark entry points

        private void OnLoadImageClick(object sender, RoutedEventArgs e)
        {
            // 保留按钮回退：如果宿主提供命令则执行，否则使用内置打开文件对话框
            if (LoadImageCommand != null && LoadImageCommand.CanExecute(null))
            {
                LoadImageCommand.Execute(null);
                return;
            }

            var ofd = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "图片文件|*.jpg;*.jpeg;*.png;*.bmp|All files|*.*",
                Title = "选择图片文件"
            };
            if (ofd.ShowDialog() == true)
            {
                LoadImage(ofd.FileName);
                UpdateMarkRectsFromItems();
            }
        }

        private void OnAddMarkClick(object sender, RoutedEventArgs e)
        {
            if (AddMarkCommand != null && AddMarkCommand.CanExecute(null))
            {
                AddMarkCommand.Execute(null);
                return;
            }
            AddMarkCentered(MarkPixelWidth, MarkPixelHeight);
        }

        // 外部也可直接调用：向 Items 中添加一个以像素为单位的矩形并同步视觉
        public void AddMarkCentered(double pixelWidth, double pixelHeight)
        {
            Items ??= new ObservableCollection<MarkItem>();
            // 以原始像素为单位居中计算
            if (SourceImage.Source is not BitmapSource bmp) return;
            var x = Math.Max(0, (bmp.PixelWidth - pixelWidth) / 2.0);
            var y = Math.Max(0, (bmp.PixelHeight - pixelHeight) / 2.0);
            var mi = new MarkItem { PixelX = x, PixelY = y, PixelWidth = pixelWidth, PixelHeight = pixelHeight };
            Items.Add(mi);
            UpdateMarkRectsFromItems();
            CreateVisualForItem(mi);
        }

        #endregion

        #region Items <-> Visuals 管理

        private void Items_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.Action == NotifyCollectionChangedAction.Add)
            {
                foreach (MarkItem mi in e.NewItems!)
                {
                    CreateVisualForItem(mi);
                }
            }
            else if (e.Action == NotifyCollectionChangedAction.Remove)
            {
                foreach (MarkItem mi in e.OldItems!)
                {
                    RemoveVisualForItem(mi);
                }
            }
            else if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                RebuildAllVisuals();
            }
            UpdateMarkRectsFromItems();
        }

        // 根据 Items 重新生成所有视觉元素
        private void RebuildAllVisuals()
        {
            foreach (var v in _visuals.Values.ToList())
                MarkCanvas.Children.Remove(v);
            _visuals.Clear();

            if (Items == null) return;
            foreach (var mi in Items)
                CreateVisualForItem(mi);
        }

        private void CreateVisualForItem(MarkItem mi)
        {
            if (Items == null) return;
            if (_visuals.ContainsKey(mi)) return;

            var rect = new Rectangle
            {
                Stroke = Brushes.Red,
                StrokeThickness = mi.IsSelected ? 3 : 2,
                Fill = new SolidColorBrush(Color.FromArgb(0x40, 0xFF, 0x00, 0x00)),
                Width = Math.Max(1, mi.PixelWidth),
                Height = Math.Max(1, mi.PixelHeight),
                ToolTip = "",
                Tag = mi
            };

            // 初始将像素坐标转换为显示坐标并设置
            UpdateVisualPositionAndSize(mi, rect);

            // 事件：选中、拖动、缩放 (Ctrl+MouseWheel)
            rect.MouseLeftButtonDown += Rect_MouseLeftButtonDown;
            rect.MouseLeftButtonUp += Rect_MouseLeftButtonUp;
            rect.MouseMove += Rect_MouseMove;
            rect.MouseWheel += Rect_MouseWheel;

            MarkCanvas.Children.Add(rect);
            _visuals[mi] = rect;

            // 监听 MarkItem 属性变化（当宿主修改 Items 中的项时同步更新视觉）
            mi.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName is nameof(MarkItem.PixelX) or nameof(MarkItem.PixelY) or nameof(MarkItem.PixelWidth) or nameof(MarkItem.PixelHeight))
                {
                    UpdateVisualPositionAndSize(mi, rect);
                    UpdateMarkRectsFromItems();
                }
                else if (e.PropertyName == nameof(MarkItem.IsSelected))
                {
                    rect.StrokeThickness = mi.IsSelected ? 3 : 2;
                }
            };
        }

        private void RemoveVisualForItem(MarkItem mi)
        {
            if (_visuals.TryGetValue(mi, out var rect))
            {
                rect.MouseLeftButtonDown -= Rect_MouseLeftButtonDown;
                rect.MouseLeftButtonUp -= Rect_MouseLeftButtonUp;
                rect.MouseMove -= Rect_MouseMove;
                rect.MouseWheel -= Rect_MouseWheel;
                MarkCanvas.Children.Remove(rect);
                _visuals.Remove(mi);
            }
        }

        // 将 MarkItem（像素）转为显示坐标并应用到 Rectangle
        private void UpdateVisualPositionAndSize(MarkItem mi, Rectangle rect)
        {
            if (SourceImage.Source is not BitmapSource bmp) return;
            double displayImageWidth = SourceImage.ActualWidth > 0 ? SourceImage.ActualWidth : SourceImage.Width;
            double displayImageHeight = SourceImage.ActualHeight > 0 ? SourceImage.ActualHeight : SourceImage.Height;
            if (displayImageWidth <= 0 || displayImageHeight <= 0) return;

            double sx = displayImageWidth / bmp.PixelWidth;
            double sy = displayImageHeight / bmp.PixelHeight;

            double left = mi.PixelX * sx;
            double top = mi.PixelY * sy;
            double w = mi.PixelWidth * sx;
            double h = mi.PixelHeight * sy;

            Canvas.SetLeft(rect, left);
            Canvas.SetTop(rect, top);
            rect.Width = Math.Max(1, w);
            rect.Height = Math.Max(1, h);
            rect.StrokeThickness = mi.IsSelected ? 3 : 2;
        }

        // 当 Items 改变后，把 Items 同步为 MarkRects (宿主可绑定 MarkRects)
        private void UpdateMarkRectsFromItems()
        {
            if (Items == null) return;
            // 若宿主未绑定 MarkRects，则保持内部不创建
            if (MarkRects == null)
            {
                // 如果需要在内部也维护 MarkRects 默认集合，可以启用下面代码：
                // MarkRects = new ObservableCollection<Rect>();
            }
            else
            {
                MarkRects.CollectionChanged -= MarkRects_CollectionChanged;
                MarkRects.Clear();
                foreach (var it in Items)
                    MarkRects.Add(new Rect(it.PixelX, it.PixelY, it.PixelWidth, it.PixelHeight));
                MarkRects.CollectionChanged += MarkRects_CollectionChanged;
            }
        }

        // 如果宿主直接修改 MarkRects（替换/编辑），同步回 Items
        private void MarkRects_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (MarkRects == null) return;
            Items ??= new ObservableCollection<MarkItem>();
            Items.CollectionChanged -= Items_CollectionChanged;
            Items.Clear();
            foreach (var r in MarkRects)
                Items.Add(new MarkItem { PixelX = r.X, PixelY = r.Y, PixelWidth = r.Width, PixelHeight = r.Height });
            Items.CollectionChanged += Items_CollectionChanged;
            RebuildAllVisuals();
        }

        #endregion

        #region Rectangle interaction (select / drag / resize with Ctrl+Wheel)

        private void Rect_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Rectangle rect) return;
            if (rect.Tag is not MarkItem mi) return;

            // 选择单个：清除其它选择（可改为 Ctrl 多选）
            foreach (var it in Items ?? Enumerable.Empty<MarkItem>()) it.IsSelected = false;
            mi.IsSelected = true;
            _activeItem = mi;

            // 开始拖动
            _dragStartDisplay = e.GetPosition(MarkCanvas);
            _dragStartItemDisplay = new Point(Canvas.GetLeft(rect), Canvas.GetTop(rect));
            rect.CaptureMouse();
            e.Handled = true;
            Focus(); // 为了接收 Delete 键
        }

        private void Rect_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is not Rectangle rect) return;
            if (rect.Tag is not MarkItem mi) return;

            rect.ReleaseMouseCapture();
            _activeItem = null;
            UpdateMarkRectsFromItems();
            e.Handled = true;
        }

        private void Rect_MouseMove(object sender, MouseEventArgs e)
        {
            if (_activeItem == null) return;
            if (!_visuals.TryGetValue(_activeItem, out var rect)) return;
            if (!rect.IsMouseCaptured) return;

            var current = e.GetPosition(MarkCanvas);
            var dx = current.X - _dragStartDisplay.X;
            var dy = current.Y - _dragStartDisplay.Y;

            // 将显示偏移转换回像素单位
            if (SourceImage.Source is not BitmapSource bmp) return;
            double displayImageWidth = SourceImage.ActualWidth > 0 ? SourceImage.ActualWidth : SourceImage.Width;
            double displayImageHeight = SourceImage.ActualHeight > 0 ? SourceImage.ActualHeight : SourceImage.Height;
            double sx = bmp.PixelWidth / displayImageWidth;
            double sy = bmp.PixelHeight / displayImageHeight;

            double newLeftDisplay = _dragStartItemDisplay.X + dx;
            double newTopDisplay = _dragStartItemDisplay.Y + dy;

            double newPixelX = Math.Max(0, newLeftDisplay * sx);
            double newPixelY = Math.Max(0, newTopDisplay * sy);

            // 限制不出图像边界（像素坐标）
            newPixelX = Math.Min(newPixelX, Math.Max(0, bmp.PixelWidth - _activeItem.PixelWidth));
            newPixelY = Math.Min(newPixelY, Math.Max(0, bmp.PixelHeight - _activeItem.PixelHeight));

            _activeItem.PixelX = newPixelX;
            _activeItem.PixelY = newPixelY;

            e.Handled = true;
        }

        // Ctrl+Wheel 在选中时缩放选中矩形（按比例）
        private void Rect_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
            if (sender is not Rectangle rect) return;
            if (rect.Tag is not MarkItem mi) return;

            double factor = e.Delta > 0 ? 1.1 : 1.0 / 1.1;
            double newW = Math.Max(1, mi.PixelWidth * factor);
            double newH = Math.Max(1, mi.PixelHeight * factor);

            // 保持居中不移动中心点（以像素坐标调整左上）
            double centerX = mi.PixelX + mi.PixelWidth / 2.0;
            double centerY = mi.PixelY + mi.PixelHeight / 2.0;
            mi.PixelWidth = newW;
            mi.PixelHeight = newH;
            mi.PixelX = Math.Max(0, Math.Min(centerX - newW / 2.0, (SourceImage.Source as BitmapSource)?.PixelWidth - newW ?? double.MaxValue));
            mi.PixelY = Math.Max(0, Math.Min(centerY - newH / 2.0, (SourceImage.Source as BitmapSource)?.PixelHeight - newH ?? double.MaxValue));

            UpdateMarkRectsFromItems();
            e.Handled = true;
        }

        #endregion

        #region Image transform / viewport logic (unchanged core ideas)

        public void LoadImage(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                throw new FileNotFoundException("Image file not found.", path);

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();

            SourceImage.Source = bitmap;
            SourceImage.Width = bitmap.PixelWidth;
            SourceImage.Height = bitmap.PixelHeight;

            MarkCanvas.Width = SourceImage.Width;
            MarkCanvas.Height = SourceImage.Height;

            // rebuild visuals because scaling basis changed
            RebuildAllVisuals();
            UpdateMarkRectsFromItems();
        }

        private void SourceImage_SizeChanged(object? sender, SizeChangedEventArgs e)
        {
            MarkCanvas.Width = SourceImage.ActualWidth;
            MarkCanvas.Height = SourceImage.ActualHeight;

            // 重新计算所有视觉元素显示位置/大小
            foreach (var kv in _visuals)
                UpdateVisualPositionAndSize(kv.Key, kv.Value);

            UpdateMarkRectsFromItems();
        }

        private void OnImageMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // 点击到矩形时不要触发图像拖动
            if (IsEventFromAnyVisual(e.OriginalSource as DependencyObject))
                return;

            if (e.LeftButton == MouseButtonState.Pressed && Keyboard.Modifiers == ModifierKeys.None)
            {
                _isDraggingImage = true;
                _start = e.GetPosition(ScrollViewer);
                _origin = new Point(ScrollViewer.HorizontalOffset, ScrollViewer.VerticalOffset);
                ImageGrid.CaptureMouse();
                e.Handled = true;
            }
        }

        private void OnImageMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isDraggingImage)
            {
                _isDraggingImage = false;
                ImageGrid.ReleaseMouseCapture();
                e.Handled = true;
            }
        }

        private void OnImageMouseMove(object sender, MouseEventArgs e)
        {
            if (_isDraggingImage)
            {
                Point p = e.GetPosition(ScrollViewer);
                ScrollViewer.ScrollToHorizontalOffset(_origin.X + (_start.X - p.X));
                ScrollViewer.ScrollToVerticalOffset(_origin.Y + (_start.Y - p.Y));
                e.Handled = true;
            }
        }

        private void OnImageMouseWheel(object sender, MouseWheelEventArgs e)
        {
            // 当 Ctrl 按下并选中标注时，交由 Rect_MouseWheel 处理（已注册），否则进行图像缩放
            if ((Keyboard.Modifiers & ModifierKeys.Control) != 0)
                return;

            double oldScale = _scaleTransform.ScaleX;
            double zoomFactor = e.Delta > 0 ? 1.1 : 1.0 / 1.1;
            double newScale = oldScale * zoomFactor;

            newScale = Math.Max(0.1, Math.Min(10.0, newScale));
            if (Math.Abs(newScale - oldScale) < 1e-6) return;

            var mouseOnViewport = e.GetPosition(ScrollViewer);
            double contentCoordX = (ScrollViewer.HorizontalOffset + mouseOnViewport.X) / oldScale;
            double contentCoordY = (ScrollViewer.VerticalOffset + mouseOnViewport.Y) / oldScale;

            _scaleTransform.ScaleX = _scaleTransform.ScaleY = newScale;

            double newOffsetX = contentCoordX * newScale - mouseOnViewport.X;
            double newOffsetY = contentCoordY * newScale - mouseOnViewport.Y;

            ScrollViewer.ScrollToHorizontalOffset(newOffsetX);
            ScrollViewer.ScrollToVerticalOffset(newOffsetY);

            e.Handled = true;
        }

        private bool IsEventFromAnyVisual(DependencyObject? source)
        {
            if (source == null) return false;
            DependencyObject current = source;
            while (current != null)
            {
                if (current is Rectangle r && _visuals.Values.Contains(r))
                    return true;
                current = VisualTreeHelper.GetParent(current);
            }
            return false;
        }

        #endregion
    }
}


















































































