using HandyControl.Controls;
using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera.CaliBoard;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Warpage.ViewModel;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using OpenCvSharp;
using OpenTK.Compute.OpenCL;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Point = System.Windows.Point;

namespace JZNB.AOI.Recipe.Warpage.Views
{
    /// <summary>
    /// WarpageMapUC.xaml 的交互逻辑
    /// </summary>
    public partial class WarpageMapUC : UserControl
    {
        private string ModuleName { get; set; } = "WarpageMeasureEditViewModel";
        private readonly WarpageMapViewModel _viewModel;
        private Dictionary<string, Tuple<int, int>> _cellDics = new Dictionary<string, Tuple<int, int>>();
        private List<Rectangle> _rects = new List<Rectangle>();
        private List<Rectangle> _rectSelect = new List<Rectangle>();

        private List<Ellipse> _positionCircles = new List<Ellipse>();
        private Brush _gridBrush = new SolidColorBrush(Colors.Gray);
        private SolidColorBrush _activeBorderBrush = new SolidColorBrush(Colors.LightGreen);
        private Rectangle? _lastRectangle;
        private TextBlock _floatingInfoTextBlock;
        private Rectangle _currentHoveredRect;


        SolidColorBrush normalFillBrush = new SolidColorBrush(Colors.LightGray);
        SolidColorBrush activeFillBrush = new SolidColorBrush(Colors.PaleGreen);

        public double Scale { get; set; } = 1;

        public WarpageMapUC()
        {
            InitializeComponent();
            _viewModel = NavService.Services!.GetRequiredService<WarpageMapViewModel>();
            DataContext = _viewModel;

            // 订阅ViewModel事件
            SubscribeToViewModelEvents();
            //Loaded += WaferMapControl_Loaded;
        }

        #region 依赖属性

        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(
                nameof(ItemsSource),
                typeof(IEnumerable<UnitInfo>),
                typeof(WarpageMapUC),
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnItemsSourceChanged));

        public IEnumerable<UnitInfo> ItemsSource
        {
            get => (IEnumerable<UnitInfo>)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as WarpageMapUC;
            if (control == null || control._viewModel == null) return;

            if (e.NewValue is IEnumerable<UnitInfo> items)
            {
                control._viewModel.ItemsSource = new ObservableCollection<UnitInfo>(items);
            }
            else
            {
                control._viewModel.ItemsSource = new ObservableCollection<UnitInfo>();
            }
        }

        public static readonly DependencyProperty SelectedUnitProperty =
            DependencyProperty.Register(
                nameof(SelectedUnit),
                typeof(UnitInfo),
                typeof(WarpageMapUC),
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnSelectedUnitChanged));

        public UnitInfo SelectedUnit
        {
            get => (UnitInfo)GetValue(SelectedUnitProperty);
            set => SetValue(SelectedUnitProperty, value);
        }

        private static void OnSelectedUnitChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not WarpageMapUC control)
                return;

            if (control._viewModel == null)
                return;

            control._viewModel.SelectedUnit = e.NewValue as UnitInfo;
        }

        #endregion

        #region ViewModel事件订阅

        private void SubscribeToViewModelEvents()
        {
            _viewModel.GridSizeChanged += (rows, cols) =>
            {
                DrawGridInsideCircleToRect(rows, cols);
            };

            _viewModel.OnCellSelectionChanged += (row, col, isSelected) =>
            {
                UpdateCellSelection(row, col, isSelected);
            };

            _viewModel.OnCellColorUpdateRequested += (row, col, value) =>
            {
                UpdateCellBackgroundColor(row, col, value);
            };

            _viewModel.OnDrawCircleRequested += (centerX, centerY, radius, borderThickness) =>
            {
                DrawCircleByPosition(centerX, centerY, radius, borderThickness);
            };

            _viewModel.OnClearAll += () =>
            {
                ClearAllPosition();
            };

            _viewModel.OnUpdataCirCleColor += (index, Pos,  value) =>
            {
                UpdataCirclesFillColor(index, Pos,  value);
            };
            _viewModel.OnDrawInit += () =>
            {
                DrawInit();
            };
        }

        #endregion

        #region 绘图方法

        private void DrawGridInsideCircleToRect(int rows, int cols)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                // 清除原有矩形
                foreach (Rectangle rect in _rects)
                {
                    WaferMapCanvas.Children.Remove(rect);
                }
                WaferMapCanvas.Children.Clear();
                _rects.Clear();
                _cellDics.Clear();
                _viewModel.rects.Clear();

                double circleCenterX = _viewModel.CircleCenter.X;
                double circleCenterY = _viewModel.CircleCenter.Y;
                double radius = _viewModel.CircleRadius;
                double canvasWidth = WaferMapCanvas.ActualWidth;
                double canvasHeight = WaferMapCanvas.ActualHeight;

                double cellWidth = 600.0 /*canvasWidth *// (cols /*+ 1*/);
                double cellHeight = 600.0 /*canvasHeight*/ / (rows /*+ 1*/);
                _viewModel.GridSize = new Point(cellWidth, cellHeight);



                for (int row = 1; row <= rows; row++)
                {
                    for (int col = 1; col <= cols; col++)
                    {
                        var unit = _viewModel.GetUnitByRowCol(row, col);
                        bool isActive = unit?.IsActive ?? false;

                        double cellLeft = (col - 1) * cellWidth;
                        double cellTop = (row - 1) * cellHeight;


                        Rectangle cellRect = new Rectangle
                        {
                            Width = cellWidth,
                            Height = cellHeight,
                            Stroke = isActive ? _activeBorderBrush : _gridBrush,
                            StrokeThickness = 0.5,
                            Fill = isActive ? activeFillBrush : normalFillBrush,
                            SnapsToDevicePixels = true,
                            Name = $"cell_{row}_{col}"
                        };

                        _cellDics.Add(cellRect.Name, new Tuple<int, int>(row, col));
                        cellRect.MouseLeftButtonDown += CellRect_MouseLeftButtonDown;

                        Canvas.SetLeft(cellRect, cellLeft);
                        Canvas.SetTop(cellRect, cellTop);
                        WaferMapCanvas.Children.Add(cellRect);
                        Canvas.SetZIndex(cellRect, 5);
                        _rects.Add(cellRect);
                        _viewModel.rects.Add(cellRect);
                    }

                }
                foreach (var item in _viewModel.unitInfos)
                {
                    UpdateCellSelection(item.Row, item.Column, true);
                }
            });
        }

        private void CellRect_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Rectangle rect && !string.IsNullOrEmpty(rect.Name) && _viewModel.isCustom)
            {
                // 调用ViewModel命令
                _viewModel.CellSelectedCommand.Execute(rect.Name);
            }
        }

        private void UpdateCellSelection(int row, int col, bool isSelected)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                var rectName = $"cell_{row}_{col}";
                var rect = _rects.FirstOrDefault(r => r.Name == rectName);

                if (rect != null)
                {
                    if (isSelected)
                    {
                        rect.Stroke = Brushes.Red;
                        rect.StrokeThickness = 1.0;
                        _lastRectangle = rect;

                    }
                    else
                    {
                        var unit = _viewModel.GetUnitByRowCol(row, col);
                        bool isActive = unit?.IsActive ?? false;
                        rect.Stroke = isActive ? _activeBorderBrush : _gridBrush;
                        rect.StrokeThickness = 0.5;
                        _lastRectangle = null;

                    }
                }
            });
        }

        private void UpdateCellBackgroundColor(int row, int col, double value)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {

                var rectName = $"cell_{row}_{col}";
                Color color = Colors.Green;
                var rect = _viewModel.rects.FirstOrDefault(r => r.Name == rectName);

                if (rect != null)
                {
                    rect.Fill = new SolidColorBrush(color);
                    // 确保浮动TextBlock存在
                    EnsureFloatingTextBlock();
                    double warpageValue = value;
                    // 添加鼠标事件
                    rect.MouseEnter += (s, e) => ShowFloatingInfo(row, col, warpageValue, rect, e);
                    rect.MouseLeave += (s, e) => HideFloatingInfo();
                }
            });
        }

        private void EnsureFloatingTextBlock()
        {
            if (_floatingInfoTextBlock == null)
            {
                _floatingInfoTextBlock = new TextBlock
                {
                    Background = Brushes.White,
                    Foreground = Brushes.Black,
                    Padding = new Thickness(6, 3, 6, 3),
                    FontSize = 12,
                    Visibility = Visibility.Collapsed,
                    IsHitTestVisible = false, // 避免干扰鼠标事件
                    RenderTransform = new TranslateTransform()
                };
                WaferMapCanvas.Children.Add(_floatingInfoTextBlock);
                Panel.SetZIndex(_floatingInfoTextBlock, int.MaxValue); // 确保在最前面
            }
        }

        private void ShowFloatingInfo(int row, int col, double warpageValue, Rectangle rect, MouseEventArgs e)
        {
            _currentHoveredRect = rect;
            var unitInfo = _viewModel.GetUnitByRowCol(row, col);
            var mousePosition = e.GetPosition(WaferMapCanvas);
            _floatingInfoTextBlock.Text =
                $"行: {row} | 列: {col}\n" +
                $"X: ({unitInfo.StagePosition.X:F5})\n" +
                $"Y: ({unitInfo.StagePosition.Y:F5})\n" +
                $"Value: ({warpageValue:F5})";

            // 设置位置（稍微偏移避免遮挡）
            Canvas.SetLeft(_floatingInfoTextBlock, mousePosition.X + 15);
            Canvas.SetTop(_floatingInfoTextBlock, mousePosition.Y + 15);

            _floatingInfoTextBlock.Visibility = Visibility.Visible;

            // 添加淡入动画
            var fadeIn = new DoubleAnimation
            {
                To = 1,
                Duration = TimeSpan.FromMilliseconds(200)
            };
            _floatingInfoTextBlock.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }

        private void HideFloatingInfo()
        {
            if (_floatingInfoTextBlock != null && _floatingInfoTextBlock.Visibility == Visibility.Visible)
            {
                // 淡出动画
                var fadeOut = new DoubleAnimation
                {
                    To = 0,
                    Duration = TimeSpan.FromMilliseconds(150)
                };

                fadeOut.Completed += (s, e) =>
                {
                    _floatingInfoTextBlock.Visibility = Visibility.Collapsed;
                    _currentHoveredRect = null;
                };

                _floatingInfoTextBlock.BeginAnimation(UIElement.OpacityProperty, fadeOut);
            }
        }
        // 在鼠标移动时更新位置
        private void WaferMapCanvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (_floatingInfoTextBlock != null &&
                _floatingInfoTextBlock.Visibility == Visibility.Visible &&
                _currentHoveredRect != null)
            {
                var mousePosition = e.GetPosition(WaferMapCanvas);
                Canvas.SetLeft(_floatingInfoTextBlock, mousePosition.X + 15);
                Canvas.SetTop(_floatingInfoTextBlock, mousePosition.Y + 15);
            }
        }



        public void DrawCircleByPosition(double centerX, double centerY, double radius, int index)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (radius <= 0) return;

                double ellipseLeft = centerX - radius;
                double ellipseTop = centerY - radius;

                Ellipse circle = new Ellipse
                {
                    Width = radius * 2,
                    Height = radius * 2,
                    Fill = new SolidColorBrush(Colors.Red),
                    Stroke = new SolidColorBrush(Colors.Red),
                    StrokeThickness = 1,
                    Tag = $"circle_{index}"
                };

                Canvas.SetLeft(circle, ellipseLeft);
                Canvas.SetTop(circle, ellipseTop);
                WaferMapCanvas.Children.Add(circle);
                Canvas.SetZIndex(circle, 10);
                _positionCircles.Add(circle);
            });
        }

        public void UpdataCirclesFillColor(int index, Position2D Pos, double value)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                try
                {
                    Ellipse circle = _positionCircles.FirstOrDefault(c => c.Tag != null && c.Tag.ToString() == $"circle_{index}");
                    circle.Fill = new SolidColorBrush(Colors.Green);
                    Canvas.SetZIndex(circle, 15);
                    EnsureFloatingTextBlock();
                    circle.MouseEnter += (s, e) => ShowFloatingCircleInfo(circle, Pos, value, e);
                    circle.MouseLeave += (s, e) => HideFloatingInfo();
                }
                catch (Exception)
                {
                    LogService.Instance.Info($"更新圆异常circle_{index}");
                }


            });
        }
        private void ShowFloatingCircleInfo(Ellipse rect, Position2D Pos, double value, MouseEventArgs e)
        {
            var mousePosition = e.GetPosition(WaferMapCanvas);


            _floatingInfoTextBlock.Text =
                $"Circle_{rect.Tag}\n" +
                $"X: {Pos.X}\n" +
                $"Y: {Pos.Y}\n" +
                $"Value: {value:F5}";

            // 设置位置（稍微偏移避免遮挡）
            Canvas.SetLeft(_floatingInfoTextBlock, mousePosition.X + 15);
            Canvas.SetTop(_floatingInfoTextBlock, mousePosition.Y + 15);

            _floatingInfoTextBlock.Visibility = Visibility.Visible;

            // 添加淡入动画
            var fadeIn = new DoubleAnimation
            {
                To = 1,
                Duration = TimeSpan.FromMilliseconds(200)
            };
            _floatingInfoTextBlock.BeginAnimation(UIElement.OpacityProperty, fadeIn);
        }

        public void ClearAllPosition()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                foreach (var circle in _positionCircles)
                {
                    WaferMapCanvas.Children.Remove(circle);
                }
                _positionCircles.Clear();
                foreach (var unitInfo in _viewModel.unitInfos)
                {
                    var unit = _viewModel.GetUnitByRowCol(unitInfo.Row, unitInfo.Column);
                    if (unit == null)
                    {
                        LogService.Instance.Warn($"获取ROW:{unitInfo.Row} COL:{unitInfo.Column} Unit数据为空", ModuleName);
                        continue;
                    }
                    var rectName = $"cell_{unit.Row}_{unit.Column}";
                    var rect = _rects.FirstOrDefault(r => r.Name == rectName);
                    bool isActive = unit?.IsActive ?? false;
                    rect!.Stroke = isActive ? _activeBorderBrush : _gridBrush;
                    rect.Fill = isActive ? activeFillBrush : normalFillBrush;
                    rect.StrokeThickness = 0.5;
                }
                _viewModel.unitInfos.Clear();
            });
        }

        #endregion

        #region 事件处理

        private void WaferMapControl_Loaded(object sender, RoutedEventArgs e)
        {
            //Task.Run(() => { DrawInit(); });
        }

        private void DrawInit()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                double canvasWidth = 600 /*Math.Min(this.ActualWidth, this.ActualHeight)*/;
                double canvasHeight = 600 /*Math.Min(this.ActualWidth, this.ActualHeight)*/;
                WaferMapCanvas.Width = canvasWidth;
                WaferMapCanvas.Height = canvasHeight;
                WaferMapCanvas.Background = Brushes.LightGray;

                _viewModel.InitializeCanvas(canvasWidth, canvasHeight);

                if (_viewModel.Rows > 100 || _viewModel.Cols > 100)
                {
                    // 可以根据需要添加其他绘制方法
                }
                else if (_viewModel.Rows > 0 && _viewModel.Cols > 0)
                {
                    DrawGridInsideCircleToRect(_viewModel.Rows, _viewModel.Cols);
                }
            });
        }

        private void WaferMapCanvas_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            Point mousePosition = e.GetPosition(WaferMapCanvas);
            if (e.Delta > 0)
            {
                Scale *= 1.1;
            }
            else
            {
                Scale *= 0.9;
            }
            scaleTransform.CenterX = mousePosition.X;
            scaleTransform.CenterY = mousePosition.Y;
            scaleTransform.ScaleX = Scale;
            scaleTransform.ScaleY = Scale;

        }

        private void WaferMapCanvas_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            Scale = 1;
            scaleTransform.ScaleX = Scale;
            scaleTransform.ScaleY = Scale;

        }

        #endregion

        #region 公共方法


        #endregion
    }
}
