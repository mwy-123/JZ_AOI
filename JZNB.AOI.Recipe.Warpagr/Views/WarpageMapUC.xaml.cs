using JZNB.AOI.Common;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Warpage.ViewModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace JZNB.AOI.Recipe.Warpage.Views
{
    /// <summary>
    /// WarpageMapUC.xaml 的交互逻辑
    /// </summary>
    public partial class WarpageMapUC : UserControl
    {
        /// <summary>
        /// 当前缩放
        /// </summary>
        private double currentScale = 1.0;
        /// <summary>
        /// 最小缩放
        /// </summary>
        private const double MinScale = 0.5;
        /// <summary>
        /// 最大缩放
        /// </summary>
        private const double MaxScale = 10.0;

        /// <summary>
        /// 点的UI元素字典
        /// </summary>
        private Dictionary<WarpageMeasurePosition, Ellipse> pointUIMap = new Dictionary<WarpageMeasurePosition, Ellipse>();

        /// <summary>
        /// 提示信息框
        /// </summary>
        private TextBlock? tooltipTextBlock;
        private Border? tooltipBorder;

        private WarpageMeasureEditViewModel? warpageVM;

        public WarpageMapUC()
        {
            InitializeComponent();
            InitializeTooltip();
            warpageVM = NavService.Services!.GetRequiredService<WarpageMeasureEditViewModel>();

            //加载事件
            warpageVM.OnLoadMap += WarpageMapUCLoaded;
            warpageVM.OnCustomMapUpdate += UpdateCustomMap;
            warpageVM.OnDotColorUpdate += UpdateDotColor;
        }

        #region VM交互更新Map
        /// <summary>
        /// 加载MAP图
        /// </summary>
        private void WarpageMapUCLoaded()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                // 加载图片
                try
                {
                    string path = warpageVM!.mapPath;

                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(path);
                    bitmap.EndInit();
                    mainImage.Source = bitmap;

                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"加载图片失败: {ex.Message}");
                }
            });
        }

        /// <summary>
        /// 更新自定义模式下的MAP
        /// </summary>
        private void UpdateCustomMap()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                overlayCanvas.Children.Clear();
                pointUIMap.Clear();
                InitializeTooltip();
            });
            DrawConcentricCircles();
            UpdatePoints();
            AddDotInMap();
        }

        /// <summary>
        /// 在图上添加点
        /// </summary>
        private void AddDotInMap()
        {
            //在图上添加点
            foreach (var point in warpageVM!.WarpageMeasure!.MeasurePoint)
            {

                Point pos = new Point { X = point.X, Y = point.Y };
                DrawSmallDot(pos, point);
            }
        }

        private void UpdateDotColor(WarpageMeasurePosition point)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Ellipse pointEllipse = pointUIMap[point];
                pointEllipse.Fill = Brushes.Green;
                pointEllipse.Stroke = Brushes.Green;
            });

        }


        #endregion

        #region 鼠标事件
        /// <summary>
        /// 鼠标滚轮事件处理 - 缩放图像
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void MainImage_MouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (mainImage.Source == null)
                return;

            Point mousePosition = e.GetPosition(mainImage);

            if (e.Delta > 0)
            {
                currentScale *= 1.1;
            }
            else
            {
                currentScale *= 0.9;
            }

            // 限制缩放范围
            currentScale = Math.Max(MinScale, Math.Min(MaxScale, currentScale));

            scaleTransform.CenterX = mousePosition.X;
            scaleTransform.CenterY = mousePosition.Y;
            scaleTransform.ScaleX = currentScale;
            scaleTransform.ScaleY = currentScale;
        }

        /// <summary>
        /// 图片鼠标左键点击创建红点
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void MainImage_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (warpageVM!.IsDefault)
            {
                return;
            }
            // 获取相对于图片的点击位置
            Point clickPoint = e.GetPosition(mainImage);
            WarpageMeasurePosition customPoint = new WarpageMeasurePosition { Index = pointUIMap.Count, X = clickPoint.X, Y = clickPoint.Y, R = 0 };
            // 创建红点
            DrawSmallDot(clickPoint, customPoint);
            warpageVM.WarpageMeasure!.MeasurePoint.Add(customPoint);

        }
        /// <summary>
        /// 小点 鼠标在上方
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Point_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender is Ellipse ellipse && ellipse.Tag is WarpageMeasurePosition point)
            {
                // 获取鼠标位置
                Point mousePosition = e.GetPosition(mainImage);
                ShowTooltip(point, mousePosition);
                // 鼠标悬停时增加点的大小
            }
        }
        /// <summary>
        /// 小点 鼠标离开
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Point_MouseLeave(object sender, MouseEventArgs e)
        {
            HideTooltip();
        }
        /// <summary>
        /// 小点 鼠标左键点击
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Point_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (warpageVM!.IsDefault)
                return;

            if (sender is Ellipse ellipse && ellipse.Tag is WarpageMeasurePosition point)
            {
                // 从Canvas移除
                overlayCanvas.Children.Remove(ellipse);

                // 从字典移除
                var key = pointUIMap.FirstOrDefault(x => x.Value == ellipse).Key;
                if (key != null)
                {
                    pointUIMap.Remove(key);
                }
                e.Handled = true;  // 阻止事件继续传递

            }
        }
        #endregion

        #region 私有方法
        /// <summary>
        /// 绘制小点
        /// </summary>
        /// <param name="position"></param>
        private void DrawSmallDot(Point position, WarpageMeasurePosition point)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                // 确保Canvas与Image对齐
                if (overlayCanvas.RenderTransform == null)
                {
                    overlayCanvas.RenderTransform = new MatrixTransform();
                }

                // 获取Image的变换
                GeneralTransform transform = mainImage.TransformToVisual(overlayCanvas);
                Point canvasPoint = transform.Transform(position);

                // 创建红色圆形
                Ellipse redDot = new Ellipse
                {
                    Width = 5,
                    Height = 5,
                    Fill = Brushes.Red,
                    Stroke = Brushes.Red,
                    StrokeThickness = 1,
                    Cursor = Cursors.Hand,
                    Tag = point
                };
                // 添加事件处理
                redDot.MouseLeftButtonDown += Point_MouseLeftButtonDown;
                redDot.MouseEnter += Point_MouseEnter;
                redDot.MouseLeave += Point_MouseLeave;
                Canvas.SetZIndex(redDot, 30);
                // 设置位置（使圆心在点击位置）
                Canvas.SetLeft(redDot, canvasPoint.X - redDot.Width / 2);
                Canvas.SetTop(redDot, canvasPoint.Y - redDot.Height / 2);

                // 添加到Canvas
                overlayCanvas.Children.Add(redDot);
                pointUIMap.Add(point, redDot);
            });
        }

        /// <summary>
        /// 隐藏提示信息
        /// </summary>
        private void HideTooltip()
        {
            if (tooltipBorder == null)
                return;
            tooltipBorder.Visibility = Visibility.Collapsed;
        }

        private void ShowTooltip(WarpageMeasurePosition point, Point mousePosition)
        {
            // 设置提示文本
            tooltipTextBlock.Text = $"点 #{point.Index}\n" +
                                   $"坐标: ({point.X:F1}, {point.Y:F1})\n";

            // 设置提示框位
            double tooltipX = mousePosition.X + 30;
            double tooltipY = mousePosition.Y + 10;
            // 确保提示框不会超出Canvas边界
            if (tooltipX + tooltipTextBlock.ActualWidth > mainImage.ActualWidth)
                tooltipX = mousePosition.X - tooltipTextBlock.ActualWidth - 20;

            if (tooltipY + tooltipTextBlock.ActualHeight > mainImage.ActualHeight)
                tooltipY = mousePosition.Y - tooltipTextBlock.ActualHeight - 20;

            Canvas.SetLeft(tooltipBorder, tooltipX);
            Canvas.SetTop(tooltipBorder, tooltipY);
            Canvas.SetZIndex(tooltipBorder, int.MaxValue);
            tooltipBorder.Visibility = Visibility.Visible;

        }

        /// <summary>
        /// 初始化提示框
        /// </summary>
        private void InitializeTooltip()
        {
            // 创建提示框边框
            tooltipBorder = new Border
            {
                Background = Brushes.White,
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(5),
                Visibility = Visibility.Collapsed,
                Opacity = 0.9
            };

            //Canvas.SetZIndex(tooltipBorder, int.MaxValue);
            // 创建提示文本
            tooltipTextBlock = new TextBlock
            {
                FontSize = 12,
                Foreground = Brushes.Black,
                TextWrapping = TextWrapping.Wrap
            };

            tooltipBorder.Child = tooltipTextBlock;

            // 添加到Canvas
            overlayCanvas.Children.Add(tooltipBorder);
        }

        /// <summary>
        /// 更新点
        /// </summary>
        private void UpdatePoints()
        {
            int pointId = 0;
            warpageVM!.WarpageMeasure!.MeasurePoint.Clear();
            // 为每个同心圆在指定角度间隔创建点
            foreach (var loopParam in warpageVM!.WarpageMeasure!.MeasureLoop)
            {
                double radius = (loopParam.X - 189.415) * 2;
                int count = loopParam.Count;

                for (int i = 0; i < count; i++)
                {
                    double angle = loopParam.Angle * (i + 1);
                    double radians = angle * Math.PI / 180;

                    // 计算点坐标
                    double x = 300 + radius * Math.Cos(radians);
                    double y = 300 + radius * Math.Sin(radians);

                    // 创建点对象
                    var point = new WarpageMeasurePosition { Index = pointId++, X = x, Y = y, R = angle };
                    warpageVM!.WarpageMeasure!.MeasurePoint.Add(point);
                }
            }
        }

        #endregion

        // 清除所有红点
        private void ClearPoints()
        {
            overlayCanvas.Children.Clear();
            pointUIMap.Clear();
        }
        /// <summary>
        /// 绘制同心圆
        /// </summary>
        private void DrawConcentricCircles()
        {
            try
            {
                Application.Current.Dispatcher.Invoke(() =>
                {
                    // 绘制多个同心圆
                    foreach (var loopParam in warpageVM!.WarpageMeasure!.MeasureLoop)
                    {
                        double radius = (loopParam.X - 189.415) * 2;
                        // 创建同心圆
                        Ellipse circle = new Ellipse
                        {
                            Width = radius * 2,
                            Height = radius * 2,
                            Stroke = Brushes.Gray,
                            StrokeThickness = 1,
                            StrokeDashArray = new DoubleCollection(new double[] { 5, 3 }),

                            // 不响应鼠标事件
                            IsHitTestVisible = false,

                            // 不需要填充效果,使用透明
                            Fill = Brushes.Transparent,
                        };
                        Canvas.SetZIndex(circle, 20);
                        // 添加到画布
                        overlayCanvas.Children.Add(circle);
                        Canvas.SetLeft(circle, 300 - radius);
                        Canvas.SetTop(circle, 300 - radius);
                    }
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"绘制同心圆失败: {ex.Message}");
            }
        }

        private void MainImage_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            currentScale = 1;
            scaleTransform.ScaleX = currentScale;
            scaleTransform.ScaleY = currentScale;
        }
    }

}
