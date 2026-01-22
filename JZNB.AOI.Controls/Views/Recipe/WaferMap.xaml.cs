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

namespace JZNB.AOI.Controls.Views.Recipe
{
    /// <summary>
    /// WaferMapControl.xaml 的交互逻辑
    /// </summary>
    public partial class WaferMap : UserControl
    {
        private int _rows = 20;
        private int _columns = 20;

        //die的真实尺寸 mm
        private double _rectWidth = 5;
        private double _rectHeight = 5;
        private double _waferRadius = 150;

        private List<WaferDie> _dies = new List<WaferDie>();
        private Ellipse _centerCircle;

        public WaferMap()
        {
            InitializeComponent();
            this.Loaded += WaferMapControl_Loaded;
        }
        private void WaferMapControl_Loaded(object sender, RoutedEventArgs e)
        {
            Initialize(_rows, _columns, _rectWidth, _rectHeight, _waferRadius);
        }

        public void Initialize(int rows, int columns,double rectWidth, double rectHeight, double circleRadius)
        {
            _rows = rows;
            _columns = columns;
            _waferRadius = circleRadius;
            _rectWidth = rectWidth;
            _rectHeight = rectHeight;
            _dies.Clear();
            mainCanvas.Children.Clear();

            DrawWaferMap();
        }

        private void DrawWaferMap()
        {
            mainCanvas.Children.Clear();
            double canvasWidth = mainCanvas.ActualWidth;
            double canvasHeight = mainCanvas.ActualHeight;

            if (canvasWidth <= 0 || canvasHeight <= 0) return;
            if(_columns * _rectWidth > _waferRadius*2 || _rows * _rectHeight > _waferRadius*2)
            {
                //尺寸或行列数不正确
                return;
            }
            //根据长款宽最小值得到圆形的半径
            double minLength = Math.Min(canvasWidth, canvasHeight);
            double radius = minLength/2;
            //得到真实半径和图像半径比例
            double radiusSacle = minLength / (_waferRadius*2) ;

            //得到矩形图像大小
            double cellWidth = radiusSacle * _rectWidth;
            double cellHeight = radiusSacle * _rectHeight;

            // 计算圆心的位置（画布中心）
            double centerX = canvasWidth / 2;
            double centerY = canvasHeight / 2;

           
            if(_rows % 2 == 0)
            {

            }
            List<Rectangle> rects = new List<Rectangle>();

            List<Point> poss = new List<Point>();
            // 绘制矩形矩阵 
            for (int row = 0; row < _rows; row++)
            {
                for (int col = 0; col < _columns; col++)
                {
                    double x = col * cellWidth;
                    double y = row * cellHeight;
                    Point point = new Point(x, y);
                    poss.Add(point);



                    // 创建矩形
                    Rectangle rect = new Rectangle
                    {
                        Width = cellWidth - 1,
                        Height = cellHeight - 1,
                        Stroke = Brushes.LightGray,
                        StrokeThickness = 0.5,
                        Fill = Brushes.White
                    };

                    rect.ToolTip = $"row:{row}-col:{col}";
                        // 添加鼠标事件
                    rect.MouseLeftButtonDown += Rect_MouseLeftButtonDown;
                    rect.MouseEnter += Rect_MouseEnter;
                    rect.MouseLeave += Rect_MouseLeave;

                    rects.Add(rect);
                    // 保存Die信息
                    WaferDie die = new WaferDie
                    {
                        Row = row,
                        Column = col,
                        Rectangle = rect,
                        X = x,
                        Y = y,
                        Width = cellWidth,
                        Height = cellHeight
                    };

                    _dies.Add(die);

                }
            }

            // 绘制中心圆
            _centerCircle = new Ellipse
            {
                Width = radius * 2,
                Height = radius * 2,
                Stroke = Brushes.Red,
                StrokeThickness = 2,
                Fill = Brushes.Transparent
            };

            Canvas.SetLeft(_centerCircle, centerX - _centerCircle.Width / 2);
            Canvas.SetTop(_centerCircle, centerY - _centerCircle.Height / 2);
            mainCanvas.Children.Add(_centerCircle);

            //计算中心点

            var rectFirst = poss.First();
            var rectLast = poss.Last();
            var rectsCenter = new Point(rectFirst.X + (rectLast.X - rectFirst.X + cellWidth) / 2, rectFirst.Y + (rectLast.Y - rectFirst.Y + cellHeight) / 2);
            double offsetX =   centerX- rectsCenter.X;
            double offsetY =   centerY - rectsCenter.Y;

            //从中心重新绘制
            for (int i = 0; i < rects.Count; i++)
            {
                var rect = rects[i];
                var pos = poss[i];
                pos.X += offsetX;
                pos.Y += offsetY;


                // 计算矩形中心点
                double rectCenterX = pos.X + cellWidth / 2;
                double rectCenterY = pos.Y + cellHeight / 2;

                // 计算矩形中心到圆心的距离
                double distance = Math.Sqrt(
                    Math.Pow(rectCenterX - centerX, 2) +
                    Math.Pow(rectCenterY - centerY, 2));

                // 将距离转换为格子单位
                //double distanceInCells = distance / Math.Min(cellWidth, cellHeight);

                // 如果矩形在圆外，跳过不显示
                /*if (distance > radius)
                    continue;*/
                Rect rectt = new Rect(pos.X, pos.Y, cellWidth, cellHeight);
                if(!IsRectInCircle(rectt,new Point(centerX, centerY), radius))
                {
                    continue;
                }
                // 设置位置
                Canvas.SetLeft(rect, pos.X);
                Canvas.SetTop(rect, pos.Y);

                // 添加到画布
                mainCanvas.Children.Add(rect);




            }



        }
        private static bool IsRectInCircle(Rect rect, Point center, double radius)
        {
            List<Point> rectPoint = new List<Point>();
            Point leftTop = new Point(rect.X, rect.Y);

            Point rightTop = new Point(rect.X + rect.Width, rect.Y);
            Point leftBottom = new Point(rect.X, rect.Y + rect.Height);
            Point rightBottom = new Point(rect.X + rect.Width, rect.Y + rect.Height);
            rectPoint.Add(leftTop);
            rectPoint.Add(rightTop);
            rectPoint.Add(rightBottom);
            rectPoint.Add(leftBottom);
            bool isInRect = true;
            foreach (Point point in rectPoint)
            {
                double dx = center.X - point.X;
                double dy = center.Y - point.Y;
                double d = Math.Sqrt(dx * dx + dy * dy);
                if (d > radius)
                {
                    isInRect = false;
                    break;
                }
                ;
            }
            return isInRect;
        }

        private bool IsInsideCircle(Point point, double width,double height,double R)
        {
           /* var leftButtom = new Point(leftTop.X, leftTop.Y + height);
            var rightButtom = new Point(leftTop.X + width, leftTop.Y + height);
            var rightTop = new Point(leftTop.X + width, leftTop.Y);*/

            double distance = Math.Sqrt(
                Math.Pow(point.X - _centerCircle.Width / 2, 2) +
                Math.Pow(point.Y - _centerCircle.Height / 2, 2));

            return distance <= _centerCircle.Width / 2;
        }

        private object CreateEnhancedTooltip(int row, int col, double distance)
        {
            StackPanel tooltipPanel = new StackPanel
            {
                Background = new LinearGradientBrush(
                    Color.FromRgb(240, 248, 255),
                    Color.FromRgb(220, 240, 255),
                    45),
               /* Padding = new Thickness(8),
                CornerRadius = new CornerRadius(4)*/
            };

            // 标题
            TextBlock title = new TextBlock
            {
                Text = "晶元位置信息",
                FontWeight = FontWeights.Bold,
                FontSize = 12,
                Foreground = Brushes.DarkBlue,
                Margin = new Thickness(0, 0, 0, 4)
            };

            // 行列信息
            TextBlock positionInfo = new TextBlock
            {
                Text = $"● 行号: {row + 1}\n● 列号: {col + 1}\n● 坐标: ({col}, {row})",
                FontSize = 11,
                Foreground = Brushes.DarkSlateGray,
                Margin = new Thickness(2, 0, 0, 4)
            };

            // 距离信息
            TextBlock distanceInfo = new TextBlock
            {
                Text = $"● 距中心: {distance:F2} 格",
                FontSize = 11,
                Foreground = Brushes.DarkGreen,
                Margin = new Thickness(2, 0, 0, 0)
            };

            // 提示文字
            TextBlock hint = new TextBlock
            {
                Text = "左键点击选中此格",
                FontSize = 10,
                FontStyle = FontStyles.Italic,
                Foreground = Brushes.Gray,
                Margin = new Thickness(0, 4, 0, 0)
            };

            tooltipPanel.Children.Add(title);
            tooltipPanel.Children.Add(positionInfo);
            tooltipPanel.Children.Add(distanceInfo);
            tooltipPanel.Children.Add(hint);

            return tooltipPanel;
        }


        private WaferDie lastSelectedDie;
        private void Rect_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Rectangle rect)
            {
                // 查找对应的Die
                WaferDie selectedDie = _dies.Find(d => d.Rectangle == rect);
              
                if (selectedDie != null)
                {

                    if (lastSelectedDie != null)
                    {
                        lastSelectedDie.Rectangle.Fill = Brushes.White;
                        // 设置选中状态
                        selectedDie.Rectangle.Fill = Brushes.LightBlue;
                        //rect.Fill = Brushes.LightBlue;
                    }
                    // 触发选中事件
                    OnDieSelected(selectedDie);
                }
                lastSelectedDie = selectedDie;
            }
        }

        private void Rect_MouseEnter(object sender, MouseEventArgs e)
        {
            /*if (sender is Rectangle rect && rect.Fill != Brushes.LightBlue)
            {
                rect.Fill = Brushes.LightYellow;
            }*/
            if (sender is Rectangle rect)
            {
                // 高亮效果
                /*if (_selectedDie == null || rect != _selectedDie.Rectangle)
                {
                    rect.Fill = new LinearGradientBrush(
                        Colors.LightYellow,
                        Colors.Yellow,
                        45);
                    rect.Stroke = Brushes.Orange;
                    rect.StrokeThickness = 2;
                }*/
                rect.Fill = Brushes.LightYellow;

    
            }
        }

        private void Rect_MouseLeave(object sender, MouseEventArgs e)
        {
            if (sender is Rectangle rect && rect.Fill != Brushes.LightBlue)
            {
                rect.Fill = Brushes.White;
            }
        }

        private void OnDieSelected(WaferDie die)
        {
            // 这里可以添加自定义事件或处理逻辑
            // 例如：更新状态栏显示选中的Die信息

            if (this.Parent is FrameworkElement parent)
            {
                DependencyObject current = parent;
                while (current != null && !(current is Window))
                {
                    current = VisualTreeHelper.GetParent(current);
                }

                if (current is Window window)
                {
                    if (window.FindName("tbSelectedInfo") is TextBlock infoText)
                    {
                        infoText.Text = $"选中: 行{die.Row + 1}, 列{die.Column + 1}";
                    }
                }
            }
        }

        private void MainCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_rows > 0 && _columns > 0)
            {
                DrawWaferMap();
            }
        }
        private void WaferMapCanvas_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            Scale = 1;
            MapScaleTransform.ScaleX = Scale;
            MapScaleTransform.ScaleY = Scale;
        }
        public double Scale { get; set; } = 1;
        private void WaferMapCanvas_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            Point mousePosition = e.GetPosition(mainCanvas);

            if (e.Delta > 0)
            {
                Scale *= 1.1;
            }
            else
            {
                if (Scale * 0.9 < 0.3)
                    return;
                Scale *= 0.9;
            }
            MapScaleTransform.CenterX = mousePosition.X;
            MapScaleTransform.CenterY = mousePosition.Y;
            MapScaleTransform.ScaleX = Scale;
            MapScaleTransform.ScaleY = Scale;
        }
     
    }
    public class WaferDie
    {
        public int Row { get; set; }
        public int Column { get; set; }
        public Rectangle Rectangle { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
    }
}
