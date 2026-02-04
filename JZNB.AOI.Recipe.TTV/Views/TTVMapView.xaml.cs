using Dm.util;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.TTV.ViewModel;
using JZNB.AOI.Recipe.Warpage.ViewModel;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
using TTVCirclePoint = JZNB.AOI.Model.RecipeModel.TTVCirclePoint;


namespace JZNB.AOI.Recipe.TTV.Views
{
    /// <summary>
    /// TTVMapView.xaml 的交互逻辑
    /// </summary>
    public partial class TTVMapView : UserControl
    {
        private const int CenterX = 300;
        private const int CenterY = 300;
        private const int Radius = 300;

        public string ModuleName { get; set; } = "TTVMapView";

        private ObservableCollection<TTVMeasureLoopData> loopDatas = new();


        // 外圆角度间隔
        private int excircleAngle = 30;

        // 存储所有点的集合
        private ObservableCollection<TTVCirclePoint> circlePoints = new ObservableCollection<TTVCirclePoint>();

        // 点的UI元素字典
        private Dictionary<TTVCirclePoint, Ellipse> pointUIMap = new Dictionary<TTVCirclePoint, Ellipse>();

        // 提示信息框
        private TextBlock? tooltipTextBlock;
        private Border? tooltipBorder;

        private TTVMeasureEditViewModel? ttvVM;

        public TTVMapView()
        {
            InitializeComponent();
            // 判断是否处于设计模式
            if (System.ComponentModel.DesignerProperties.GetIsInDesignMode(this))
                return;
            ttvVM = NavService.Services!.GetRequiredService<TTVMeasureEditViewModel>();

            //InitializeTooltip();    // 初始化提示框
            //DrawExcircle();
            //DrawAngleLines();
            //DrawAngleLabels();
            ttvVM.OnTTVMapUpdata += UpdataTTVMap;
            ttvVM.OnTTVMapInitialize += InitializeTTVMap;
            ttvVM.OnPointMapUpdata += UpdataPointMap;
        }

        /// <summary>
        /// 初始化基本形状
        /// </summary>
        private void InitializeBaseMap()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                MainCanvas.Children.Clear();
                InitializeTooltip();    // 初始化提示框
                DrawExcircle();
                DrawAngleLines();
                DrawAngleLabels();
                DrawConcentricCircles(); // 绘制同心圆
                DrawPoints();           // 绘制点
            });

        }

        /// <summary>
        /// 更新
        /// </summary>
        private void UpdataTTVMap()
        {
            try
            {
                loopDatas = ttvVM!.TTVMeasure!.MeasureLoopData;
                UpdataPoints();     // 更新点集合
                InitializeBaseMap();
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"更新TTVMap异常:{ex.Message}");
            }

        }
        /// <summary>
        /// 首次加载
        /// </summary>
        private void InitializeTTVMap()
        {
            try
            {
                loopDatas = ttvVM!.TTVMeasure!.MeasureLoopData;
                InitializePoints();     // 初始化点集合
                InitializeBaseMap();
            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"首次加载TTVMap异常:{ex.Message}");
            }


        }

        private void UpdataPointMap(TTVCirclePoint point)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Ellipse pointEllipse = pointUIMap[point];
                pointEllipse.Fill = Brushes.Green;
            });

        }

        // 初始化提示框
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

            Canvas.SetZIndex(tooltipBorder, int.MaxValue);
            // 创建提示文本
            tooltipTextBlock = new TextBlock
            {
                FontSize = 12,
                Foreground = Brushes.Black,
                TextWrapping = TextWrapping.Wrap
            };

            tooltipBorder.Child = tooltipTextBlock;

            // 添加到Canvas
            MainCanvas.Children.Add(tooltipBorder);
        }

        // 显示提示信息
        private void ShowTooltip(TTVCirclePoint point, Point mousePosition)
        {
            // 设置提示文本
            tooltipTextBlock.Text = $"点 #{point.Id}\n" +
                                   $"半径: {point.Radius}\n" +
                                   $"角度: {point.Angle}°\n" +
                                   $"坐标: ({point.X:F1}, {point.Y:F1})\n" +
                                   $"状态: {(point.IsSelected ? "选中" : "未选中")}";

            // 设置提示框位置（鼠标右下方，偏移20像素）
            double tooltipX = mousePosition.X + 20;
            double tooltipY = mousePosition.Y - 30;

            // 确保提示框不会超出Canvas边界
            //if (tooltipX + tooltipBorder.ActualWidth > MainCanvas.ActualWidth)
            //    tooltipX = mousePosition.X - tooltipBorder.ActualWidth - 10;

            //if (tooltipY + tooltipBorder.ActualHeight > MainCanvas.ActualHeight)
            //    tooltipY = mousePosition.Y - tooltipBorder.ActualHeight - 10;

            Canvas.SetLeft(tooltipBorder, tooltipX);
            Canvas.SetTop(tooltipBorder, tooltipY);

            tooltipBorder.Visibility = Visibility.Visible;
        }

        // 隐藏提示信息
        private void HideTooltip()
        {
            if (tooltipBorder == null)
                return;
            tooltipBorder.Visibility = Visibility.Collapsed;
        }



        /// <summary>
        /// // 初始化点集合
        /// </summary>
        private void UpdataPoints()
        {
            int pointId = 0;
            circlePoints.Clear();
            // 为每个同心圆在指定角度间隔创建点
            foreach (var datas in loopDatas)
            {
                datas.CirclePoint.Clear();
                double angle = 0;
                double radius = datas.XAxisPosition;
                int count = (int)(360 / datas.AngleSpace);
                for (int i = 0; i < count; i++)
                {
                    double radians = angle * Math.PI / 180;

                    // 计算点坐标
                    double x = CenterX + radius * Math.Cos(radians);
                    double y = CenterY + radius * Math.Sin(radians);

                    // 创建点对象
                    var point = new TTVCirclePoint { Id = pointId++, X = x, Y = y, Radius = radius, Angle = angle };
                    circlePoints.Add(point);
                    datas.CirclePoint.Add(point);
                    angle += datas.AngleSpace;
                }
            }
        }
        /// <summary>
        /// // 初始化点集合
        /// </summary>
        private void InitializePoints()
        {
            int pointId = 0;

            // 为每个同心圆在指定角度间隔创建点
            foreach (var datas in loopDatas)
            {
                foreach (var point in datas.CirclePoint)
                {
                    circlePoints.Add(point);
                }
            }
        }

        /// <summary>
        /// 绘制同心圆
        /// </summary>
        private void DrawConcentricCircles()
        {

            Application.Current.Dispatcher.Invoke(() =>
            {
                // 绘制多个同心圆
                foreach (var datas in loopDatas)
                {
                    double radius = datas.XAxisPosition;
                    // 创建同心圆
                    Ellipse circle = new Ellipse();

                    // 设置圆的属性
                    circle.Width = radius * 2;
                    circle.Height = radius * 2;
                    circle.Stroke = Brushes.Black;
                    circle.StrokeThickness = 1;
                    circle.StrokeDashArray = new DoubleCollection(new double[] { 5, 3 }); // 虚线样式

                    // 不同半径的圆使用不同颜色（可选）
                    //if (radius == circleRadii.Max())
                    //{
                    //    circle.Stroke = Brushes.DarkBlue;
                    //}
                    //else if (radius == circleRadii.Min())
                    //{
                    //    circle.Stroke = Brushes.DarkGreen;
                    //}
                    circle.Stroke = Brushes.Gray;

                    // 透明的填充
                    circle.Fill = new SolidColorBrush(Color.FromArgb(10, 135, 206, 250));

                    // 添加到画布
                    MainCanvas.Children.Add(circle);
                    Canvas.SetLeft(circle, CenterX - radius);
                    Canvas.SetTop(circle, CenterY - radius);

                    // 添加半径标签
                    DrawRadiusLabel(radius);
                }

            });
        }

        private void DrawRadiusLabel(double radius)
        {
            // 在右侧标注半径值
            TextBlock radiusLabel = new TextBlock
            {
                Text = $"{radius}",
                FontSize = 10,
                FontWeight = FontWeights.Black,
                Foreground = Brushes.Black,
                Background = Brushes.White,
                Padding = new Thickness(2),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = System.Windows.VerticalAlignment.Center
            };

            MainCanvas.Children.Add(radiusLabel);
            Canvas.SetLeft(radiusLabel, CenterX + radius + 5);
            Canvas.SetTop(radiusLabel, CenterY - 20);
        }

        private void DrawPoints()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                foreach (var datas in loopDatas)
                {
                    foreach (var point in datas.CirclePoint)
                    {
                        // 创建点UI元素
                        Ellipse pointEllipse = new Ellipse
                        {
                            Width = 8,
                            Height = 8,
                            Fill = point.IsSelected ? Brushes.Red : Brushes.LightGray,
                            Stroke = point.IsSelected ? Brushes.DarkRed : Brushes.DarkGray,
                            StrokeThickness = 1,
                            Cursor = Cursors.Hand,
                            Tag = point // 存储点对象引用
                        };

                        // 添加事件处理
                        pointEllipse.MouseLeftButtonDown += Point_MouseLeftButtonDown;
                        pointEllipse.MouseEnter += Point_MouseEnter;
                        pointEllipse.MouseLeave += Point_MouseLeave;

                        // 添加到画布
                        MainCanvas.Children.Add(pointEllipse);
                        Canvas.SetLeft(pointEllipse, point.X - 4);
                        Canvas.SetTop(pointEllipse, point.Y - 4);

                        // 存储到字典
                        pointUIMap[point] = pointEllipse;
                    }
                }

                //foreach (var point in circlePoints)
                //{
                //    // 创建点UI元素
                //    Ellipse pointEllipse = new Ellipse
                //    {
                //        Width = 8,
                //        Height = 8,
                //        Fill = point.IsSelected ? Brushes.Red : Brushes.LightGray,
                //        Stroke = point.IsSelected ? Brushes.DarkRed : Brushes.DarkGray,
                //        StrokeThickness = 1,
                //        Cursor = Cursors.Hand,
                //        Tag = point // 存储点对象引用
                //    };

                //    // 添加事件处理
                //    pointEllipse.MouseLeftButtonDown += Point_MouseLeftButtonDown;
                //    pointEllipse.MouseEnter += Point_MouseEnter;
                //    pointEllipse.MouseLeave += Point_MouseLeave;

                //    // 添加到画布
                //    MainCanvas.Children.Add(pointEllipse);
                //    Canvas.SetLeft(pointEllipse, point.X - 4);
                //    Canvas.SetTop(pointEllipse, point.Y - 4);

                //    // 存储到字典
                //    pointUIMap[point] = pointEllipse;
                //}
            });
        }

        private void Point_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender is Ellipse ellipse && ellipse.Tag is TTVCirclePoint point)
            {
                // 获取鼠标位置（相对于Canvas）
                Point mousePosition = e.GetPosition(MainCanvas);
                ShowTooltip(point, mousePosition);

                // 鼠标悬停时增加点的大小
                ellipse.Width = 10;
                ellipse.Height = 10;
                Canvas.SetLeft(ellipse, point.X - 5);
                Canvas.SetTop(ellipse, point.Y - 5);
            }
        }

        private void Point_MouseLeave(object sender, MouseEventArgs e)
        {
            HideTooltip();

            if (sender is Ellipse ellipse && ellipse.Tag is TTVCirclePoint point)
            {
                // 恢复点的大小
                ellipse.Width = 8;
                ellipse.Height = 8;
                Canvas.SetLeft(ellipse, point.X - 4);
                Canvas.SetTop(ellipse, point.Y - 4);
            }
        }

        private void Point_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Ellipse ellipse && ellipse.Tag is TTVCirclePoint point)
            {
                // 切换选中状态
                point.IsSelected = !point.IsSelected;

                // 更新UI颜色
                ellipse.Fill = point.IsSelected ? Brushes.Red : Brushes.LightGray;
                ellipse.Stroke = point.IsSelected ? Brushes.DarkRed : Brushes.DarkGray;

                // 更新提示信息
                if (tooltipBorder.Visibility == Visibility.Visible)
                {
                    Point mousePosition = e.GetPosition(MainCanvas);
                    ShowTooltip(point, mousePosition);
                }

                // 更新选中计数（如果需要）
                UpdateSelectedCount();

                e.Handled = true;
            }
        }

        private void UpdateSelectedCount()
        {
            // 如果需要统计显示，可以在这里更新UI
            int selectedCount = circlePoints.Count(p => p.IsSelected);
            // 可以在这里更新某个TextBlock的显示
        }

        // 获取所有选中的点
        public List<TTVCirclePoint> GetSelectedPoints()
        {
            return circlePoints.Where(p => p.IsSelected).ToList();
        }

        // 获取特定半径的选中的点
        public List<TTVCirclePoint> GetSelectedPointsByRadius(int radius)
        {
            return circlePoints.Where(p => p.IsSelected && p.Radius == radius).ToList();
        }

        /// <summary>
        /// 绘制最外层的大圆
        /// </summary>
        private void DrawExcircle()
        {
            // 绘制最外层的大圆
            Ellipse outerCircle = new Ellipse();
            outerCircle.Width = Radius * 2;
            outerCircle.Height = Radius * 2;
            outerCircle.Stroke = Brushes.Black;
            outerCircle.StrokeThickness = 2;
            outerCircle.Fill = new SolidColorBrush(Color.FromArgb(30, 135, 206, 250));

            MainCanvas.Children.Add(outerCircle);
            Canvas.SetLeft(outerCircle, CenterX - Radius);
            Canvas.SetTop(outerCircle, CenterY - Radius);
            // 标记圆心
            Ellipse centerPoint = new Ellipse
            {
                Width = 10,
                Height = 10,
                Fill = Brushes.Red,
                Stroke = Brushes.DarkRed,
                StrokeThickness = 1
            };

            MainCanvas.Children.Add(centerPoint);
            Canvas.SetLeft(centerPoint, CenterX - 5);
            Canvas.SetTop(centerPoint, CenterY - 5);
        }

        private void DrawAngleLines()
        {
            // 为每个指定角度间隔绘制虚线
            for (int angle = 0; angle < 360; angle += excircleAngle)
            {
                double radians = angle * Math.PI / 180;

                // 计算圆上的点坐标
                double x = CenterX + Radius * Math.Cos(radians);
                double y = CenterY + Radius * Math.Sin(radians);

                // 创建虚线
                Line line = new Line
                {
                    X1 = CenterX,
                    Y1 = CenterY,
                    X2 = x,
                    Y2 = y,
                    Stroke = Brushes.Gray,
                    StrokeThickness = 1,
                    StrokeDashArray = new DoubleCollection(new double[] { 5, 5 }) // 虚线样式
                };

                // 根据角度设置不同的颜色
                if (angle % 90 == 0)
                {
                    line.Stroke = Brushes.Blue; // 0°, 90°, 180°, 270°用蓝色
                    line.StrokeThickness = 1.5;
                }
                else if (angle % 45 == 0)
                {
                    line.Stroke = Brushes.Green; // 45°, 135°, 225°, 315°用绿色
                }

                MainCanvas.Children.Add(line);
            }
        }

        private void DrawAngleLabels()
        {
            for (int angle = 0; angle < 360; angle += excircleAngle)
            {
                double radians = angle * Math.PI / 180;

                // 计算标签位置（在圆外，距离圆心320的位置）
                double labelDistance = 320; // 比半径稍大
                double x = CenterX + labelDistance * Math.Cos(radians);
                double y = CenterY + labelDistance * Math.Sin(radians);

                // 创建角度标签
                TextBlock label = new TextBlock
                {
                    Text = $"{angle}°",
                    FontSize = 12,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.Black,
                    Background = Brushes.White,
                    Padding = new Thickness(2),
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    VerticalAlignment = System.Windows.VerticalAlignment.Center
                };

                // 根据角度调整标签位置，使其更易读
                if (angle == 0)
                {
                    x += 10; // 右移
                }
                else if (angle == 90)
                {
                    y += 5; // 上移
                }
                else if (angle == 180)
                {
                    x -= 10; // 左移
                }
                else if (angle == 270)
                {
                    y -= 10; // 下移
                }
                else if (angle > 0 && angle < 180)
                {
                    // 下半圆：标签下移
                    y += 10;
                }
                else
                {
                    // 上半圆：标签上移
                    y -= 10;
                }

                MainCanvas.Children.Add(label);
                Canvas.SetLeft(label, x - 10); // 调整位置使文本居中
                Canvas.SetTop(label, y - 8);

                // 为特殊角度添加更明显的标记
                if (angle % 90 == 0)
                {
                    // 在圆上标记点
                    Ellipse point = new Ellipse
                    {
                        Width = 6,
                        Height = 6,
                        Fill = Brushes.Blue,
                        Stroke = Brushes.DarkBlue
                    };

                    double pointX = CenterX + Radius * Math.Cos(radians);
                    double pointY = CenterY + Radius * Math.Sin(radians);

                    MainCanvas.Children.Add(point);
                    Canvas.SetLeft(point, pointX - 3);
                    Canvas.SetTop(point, pointY - 3);
                }
            }
        }
    }
}

