using JZNB.AOI.Common;
using JZNB.AOI.Model;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Security.Policy;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Shapes;
using static System.Formats.Asn1.AsnWriter;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using Point = System.Windows.Point;
using Rectangle = System.Windows.Shapes.Rectangle;

namespace JZNB.AOI.Controls.Views.Recipe
{
    public partial class WaferMapControl : UserControl
    {
        public WaferMapControl()
        {
            InitializeComponent();
            Loaded += WaferMapControl_Loaded; ;
      
        }
        


        #region ItemsSource 依赖属性
        public IEnumerable ItemsSource
        {
            get { return (IEnumerable)GetValue(ItemsSourceProperty); }
            set { SetValue(ItemsSourceProperty, value); }
        }

        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(
                nameof(ItemsSource),
                typeof(IEnumerable),
                typeof(WaferMapControl),
                new FrameworkPropertyMetadata(
                    null,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnItemsSourceChanged));

        private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as WaferMapControl;
            // 可以在这里添加集合变更时的逻辑
            control?.OnItemsSourceChanged(e.OldValue, e.NewValue);
        }

        private void OnItemsSourceChanged(object oldValue, object newValue)
        {
     
            Dictionary<int, int> rowCol = new Dictionary<int, int>();

            // 自定义逻辑
            if (newValue is IEnumerable<UnitInfo> waferMapItems)
            {

                // 获取数据源
                foreach (var item in waferMapItems)
                {
                    if (rowCol.ContainsKey(item.Row))
                    {
                        rowCol[item.Row] = rowCol[item.Row] + 1;
                    }
                    else
                    {
                        rowCol.Add(item.Row, 0);
                    }
                }
                ;
                _rows = rowCol.Keys.Max();
                _cols = rowCol.Values.Max();


                /*var unitd = waferMapItems.FirstOrDefault();
                double unitWidth = unitd.Width;
                double unitHeight = unitd.Height;
                int rows = rowCol.Keys.Max();
                int cols = rowCol.Values.Max();
                if (rows <= 0 || cols <= 0) return;

                double canvasWidth = WaferMapCanvas.ActualWidth;
                double canvasHeight = WaferMapCanvas.ActualHeight;

                // 计算格子大小
                double cellWidth = canvasWidth / cols;
                double cellHeight = canvasHeight / rows;

                // 获取格子线颜色
                System.Windows.Media.Color gridColor = Colors.Black;

                // 绘制垂直线
                for (int col = 0; col <= cols; col++)
                {
                    Line verticalLine = new Line
                    {
                        X1 = col * cellWidth,
                        Y1 = 0,
                        X2 = col * cellWidth,
                        Y2 = canvasHeight,
                        Stroke = new SolidColorBrush(gridColor),
                        StrokeThickness = 0.5
                    };
                    WaferMapCanvas.Children.Add(verticalLine);
                }

                // 绘制水平线
                for (int row = 0; row <= rows; row++)
                {
                    Line horizontalLine = new Line
                    {
                        X1 = 0,
                        Y1 = row * cellHeight,
                        X2 = canvasWidth,
                        Y2 = row * cellHeight,
                        Stroke = new SolidColorBrush(gridColor),
                        StrokeThickness = 0.5
                    };
                    WaferMapCanvas.Children.Add(horizontalLine);
                }

                // 添加行列标签
                for (int row = 0; row <= rows; row++)
                {
                    for (int col = 0; col <= cols; col++)
                    {
                        if (row == 0 || col == 0) // 只在外边缘显示标签
                        {
                            TextBlock label = new TextBlock
                            {
                                Text = row == 0 && col > 0 ? col.ToString() :
                                       col == 0 && row > 0 ? row.ToString() : "",
                                FontSize = 10,
                                Foreground = Brushes.DarkBlue,
                                HorizontalAlignment = HorizontalAlignment.Center,
                                VerticalAlignment = VerticalAlignment.Center
                            };

                            Canvas.SetLeft(label, col * cellWidth + 5);
                            Canvas.SetTop(label, row * cellHeight + 5);
                            WaferMapCanvas.Children.Add(label);
                        }
                    }
                */





            }

            //根据获得的行列生成长方形


        }

        #endregion


        #region Draw Grid

        private void DrawGridInsideCircleToGrid(int rows, int cols)
        {
            double canvasWidth = WaferMapCanvas.Width;
            double canvasHeight = WaferMapCanvas.Height;

            double cellWidth = canvasWidth / cols;
            double cellHeight = canvasHeight / rows;
            _girdSize = new Point(cellWidth, cellHeight);
            Color gridColor = Colors.Gray;
            Brush gridBrush = new SolidColorBrush(gridColor);

            // 绘制垂直线（只绘制在圆形内的部分）
            for (int col = 0; col <= cols; col++)
            {
                double x = col * cellWidth;

                // 计算这条垂直线与圆的交点
                List<Point> intersections = GetLineCircleIntersections(
                    new Point(x, 0), new Point(x, canvasHeight));

                if (intersections.Count == 2)
                {
                    // 绘制两个交点之间的线段
                    Line lineSegment = new Line
                    {
                        X1 = x,
                        Y1 = intersections[0].Y,
                        X2 = x,
                        Y2 = intersections[1].Y,
                        Stroke = gridBrush,
                        StrokeThickness = 0.5
                    };
                    WaferMapCanvas.Children.Add(lineSegment);
                }
                else if (intersections.Count == 1)
                {
                    // 如果只有一个交点（相切），画一个点
                    Ellipse dot = new Ellipse
                    {
                        Width = 3,
                        Height = 3,
                        Fill = gridBrush
                    };
                    Canvas.SetLeft(dot, x - 1.5);
                    Canvas.SetTop(dot, intersections[0].Y - 1.5);
                    WaferMapCanvas.Children.Add(dot);
                }
            }

            // 绘制水平线（只绘制在圆形内的部分）
            for (int row = 0; row <= rows; row++)
            {
                double y = row * cellHeight;

                // 计算这条水平线与圆的交点
                List<Point> intersections = GetLineCircleIntersections(
                    new Point(0, y), new Point(canvasWidth, y));

                if (intersections.Count == 2)
                {
                    // 绘制两个交点之间的线段
                    Line lineSegment = new Line
                    {
                        X1 = intersections[0].X,
                        Y1 = y,
                        X2 = intersections[1].X,
                        Y2 = y,
                        Stroke = gridBrush,
                        StrokeThickness = 0.5
                    };
                    WaferMapCanvas.Children.Add(lineSegment);
                }
                else if (intersections.Count == 1)
                {
                    // 如果只有一个交点（相切），画一个点
                    /*Ellipse dot = new Ellipse
                    {
                        Width = 3,
                        Height = 3,
                        Fill = gridBrush
                    };
                    Canvas.SetLeft(dot, intersections[0].X - 1.5);
                    Canvas.SetTop(dot, y - 1.5);
                    WaferMapCanvas.Children.Add(dot);*/
                }
            }

            // 绘制格子交点（在圆形内的）
            for (int row = 0; row <= rows; row++)
            {
                for (int col = 0; col <= cols; col++)
                {
                    double x = col * cellWidth;
                    double y = row * cellHeight;
                    Point gridPoint = new Point(x, y);

                    /*if (IsPointInCircle(gridPoint))
                    {
                        Ellipse dot = new Ellipse
                        {
                            Width = 3,
                            Height = 3,
                            Fill = Brushes.Red
                        };
                        Canvas.SetLeft(dot, x - 1.5);
                        Canvas.SetTop(dot, y - 1.5);
                        WaferMapCanvas.Children.Add(dot);
                    }*/
                }
            }
        }
        private Dictionary<string, UnitInfo> cellDics = new Dictionary<string, UnitInfo>();
        private void DrawGridInsideCircleToRect(int rows, int cols )
        {
            cellDics.Clear();
            double circleCenterX = _circleCenter.X;
            double circleCenterY = _circleCenter.Y;
            double radius = _circleRadius;

            double canvasWidth = WaferMapCanvas.Width;
            double canvasHeight = WaferMapCanvas.Height;

            double cellWidth = canvasWidth / cols;
            double cellHeight = canvasHeight / rows;
            _girdSize = new Point(cellWidth, cellHeight);
            Color gridColor = Colors.Gray;
            Brush gridBrush = new SolidColorBrush(gridColor);
            int i = 0;
            // 绘制格子单元格（只绘制在圆形内的）
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    if (!IsUnitActive(row, col))
                    {
                        continue;
                    }
                    double cellLeft = col * cellWidth;
                    double cellTop = row * cellHeight;
                    double cellRight = cellLeft + cellWidth;
                    double cellBottom = cellTop + cellHeight;

                    // 计算单元格中心点
                    double cellCenterX = cellLeft + cellWidth / 2;
                    double cellCenterY = cellTop + cellHeight / 2;

                    // 检查单元格是否在圆形内（使用中心点判断）
                    double dx = cellCenterX - circleCenterX;
                    double dy = cellCenterY - circleCenterY;
                    double distanceSquared = dx * dx + dy * dy;

                    //if (distanceSquared <= radius * radius)
                    Rect rect = new Rect();
                    rect.X = cellLeft;
                    rect.Y = cellTop;
                    rect.Width = cellRight - cellLeft;
                    rect.Height = cellBottom - cellTop;

                    if (IsRectInCircle(rect , _circleCenter, radius) )
                    {
                        Color color = Colors.LightGreen;
                        // 绘制单元格边框
                        Rectangle cellRect = new Rectangle
                        {
                            
                            Width = cellWidth,
                            Height = cellHeight,
                            Stroke = gridBrush,
                            StrokeThickness = 0.5,
                            Fill = new SolidColorBrush(color)
                        };
                      
                        cellRect.Name = "cell"+i.ToString();
                        cellDics.Add("cell" + i.ToString(), GetUninByRowCol(col,row));
                        cellRect.MouseLeftButtonDown += CellRect_MouseLeftButtonDown; ;
                        Canvas.SetLeft(cellRect, cellLeft);
                        Canvas.SetTop(cellRect, cellTop);
                        WaferMapCanvas.Children.Add(cellRect);
                        i++;
                        // 在单元格中心显示坐标
                        /*TextBlock coordText = new TextBlock
                        {
                            Text = $"{row},{col}",
                            FontSize = 8,
                            Foreground = Brushes.DarkBlue,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center
                        };

                        Canvas.SetLeft(coordText, cellLeft + 2);
                        Canvas.SetTop(coordText, cellTop + 2);
                        WaferMapCanvas.Children.Add(coordText);*/
                    }
                }
            }

            // 可选：绘制完整的格子线（但只在圆形内可见）
            // 由于单元格已经绘制，这里可以跳过，或者添加更细的线
        }
        private void DrawRectByStagePos()
        {

            cellDics.Clear();
            //mm
            double waferR = 150;
            double waferCenterX = 0;
            double waferCenterY = 0;

            //映射 圆心对圆心偏移量，倍数（对比半径）
            double ofsetX = waferCenterX - _circleCenter.X;
            double ofsetY = waferCenterY - _circleCenter.Y;
            double scale = waferR / _circleRadius;
            int i = 0;
            if (ItemsSource is IEnumerable<UnitInfo>)
            {
                foreach (UnitInfo item in ItemsSource)
                {
                    if (!item.IsActive)
                    {
                        continue;
                    }
                    double rectCanvensX = (item.StagePosition.X - waferCenterX) / scale - ofsetX;
                    double rectCanvensY = (item.StagePosition.Y - waferCenterY) / scale - ofsetY;
                    double rectWidth = item.Width / scale;
                    double rectHeight = item.Height / scale;
                    Rectangle rect = new Rectangle
                    {
                        Width = rectWidth,
                        Height = rectHeight,
                        Stroke = Brushes.Red,
                        StrokeThickness = 0.5,
                        Fill = Brushes.Transparent
                    };
                    double cellLeft = rectCanvensX - rectWidth / 2;
                    double cellTop = rectCanvensY - rectHeight / 2;
                    Canvas.SetLeft(rect, cellLeft);
                    Canvas.SetTop(rect, cellTop);
                    WaferMapCanvas.Children.Add(rect);

                    rect.Name = "cell" + i.ToString();
                    cellDics.Add("cell" + i.ToString(), item);
                    rect.MouseLeftButtonDown += CellRect_MouseLeftButtonDown; ;
                    i++;
                }
            }




            // 可选：绘制完整的格子线（但只在圆形内可见）
            // 由于单元格已经绘制，这里可以跳过，或者添加更细的线
        }
        private bool IsUnitActive(int row, int col)
        {

            if (ItemsSource is IEnumerable<UnitInfo>)
            {
                foreach (UnitInfo item in ItemsSource)
                {
                    if (item.Row == row && item.Column == col)
                    {
                        if (item.IsActive)
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
            else
            {
                return false;
            }

        }
        private UnitInfo GetUninByRowCol(int row, int col)
        {
            if (ItemsSource is IEnumerable<UnitInfo>)
            {
                foreach (UnitInfo item in ItemsSource)
                {
                    if (item.Row == row && item.Column == col)
                    {
                        return item;
                    }
                }
                return null;

            }
            else
            {
                return null;
            }
        }
        private void CellRect_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var ceelRect = sender as Rectangle;
            var rowCol = cellDics[ceelRect.Name];
            ;
        }

        private static bool IsRectInCircle(Rect rect, Point center,double radius)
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
                double d =  Math.Sqrt(dx * dx + dy * dy);
                if (d > radius)
                {
                    isInRect = false;
                    break;
                }
                ;
            }
            return isInRect;
        }
        private List<Point> GetLineCircleIntersections(Point lineStart, Point lineEnd)
        {
            List<Point> intersections = new List<Point>();

            // 垂直线
            if (Math.Abs(lineStart.X - lineEnd.X) < 0.001)
            {
                double x = lineStart.X;
                double dx = x - _circleCenter.X;

                if (Math.Abs(dx) <= _circleRadius)
                {
                    double dy = Math.Sqrt(_circleRadius * _circleRadius - dx * dx);
                    intersections.Add(new Point(x, _circleCenter.Y - dy));
                    intersections.Add(new Point(x, _circleCenter.Y + dy));
                }
                else if (Math.Abs(Math.Abs(dx) - _circleRadius) < 0.001)
                {
                    // 相切
                    intersections.Add(new Point(x, _circleCenter.Y));
                }
            }
            // 水平线
            else if (Math.Abs(lineStart.Y - lineEnd.Y) < 0.001)
            {
                double y = lineStart.Y;
                double dy = y - _circleCenter.Y;

                if (Math.Abs(dy) <= _circleRadius)
                {
                    double dx = Math.Sqrt(_circleRadius * _circleRadius - dy * dy);
                    intersections.Add(new Point(_circleCenter.X - dx, y));
                    intersections.Add(new Point(_circleCenter.X + dx, y));
                }
                else if (Math.Abs(Math.Abs(dy) - _circleRadius) < 0.001)
                {
                    // 相切
                    intersections.Add(new Point(_circleCenter.X, y));
                }
            }

            return intersections;
        }
        private Point GetCircleCenter()
        {
            return WaferCircle.Center;
        }
        private bool IsPointInCircle(Point point)
        {
            double dx = point.X - _circleCenter.X;
            double dy = point.Y - _circleCenter.Y;
            return dx * dx + dy * dy <= _circleRadius * _circleRadius;
        }

        private Color GetColorFromComboBox(ComboBox comboBox)
        {
            if (comboBox.SelectedItem is ComboBoxItem selectedItem)
            {
                string colorName = selectedItem.Content.ToString();
                return (Color)ColorConverter.ConvertFromString(colorName);
            }
            return Colors.Gray;
        }
        #endregion

        private void WaferMapControl_Loaded(object sender, RoutedEventArgs e)
        {
            DrawInit();
        }

        double waferRadius = 300;
        private Point _circleCenter = new Point(0, 0);
        private double _circleRadius = 0;
        private double _circleWidth;
        private double _circleHeight;

        private Point _girdSize = new Point(0, 0);

        int _rows;
        int _cols;

        private NotchDirection _notchDirection = NotchDirection.Top;
        private void DiawSector(NotchDirection notchType)
        { 
            //Path path = new Path();
     
            double radius = WaferCircle.RadiusX;
            Point center = GetCircleCenter();
            Path notch = new Path();
            notch.StrokeThickness = 1;
            notch.Stroke = Brushes.Black;
            notch.Fill = Brushes.AliceBlue;
            var pthGeometry = new PathGeometry();
            PathFigure NotchFigure = new PathFigure();
            if (notchType == NotchDirection.Top)
            {
                double startPosX = center.X;
                
                double startPosY = radius / 15;
                if(startPosY > _girdSize.Y)
                {
                    startPosY = _girdSize.Y/2 ;
                
                }
                if (startPosY > _circleRadius / 15)
                {
                    startPosY = _circleRadius / 15;
                }
                NotchFigure.StartPoint = new Point(startPosX, startPosY);
                double rightAngleRadians = 300 * Math.PI / 180.0;
                double leftAngleRadians = 240 * Math.PI / 180.0;
                // <LineSegment x:Name="NotchLine1" Point="290,2"/>
            
                double line1X = startPosX + startPosY * Math.Cos(leftAngleRadians);
                double line1Y = startPosY + startPosY * Math.Sin(leftAngleRadians);
                LineSegment NotchLine1 = new LineSegment() ;
                NotchLine1.Point = new Point(line1X, line1Y);
                NotchFigure.Segments.Add(NotchLine1);
                //<ArcSegment x:Name="NotchArc" Point="310,2" Size="280,600" SweepDirection="Clockwise" IsLargeArc="False" />
                double arcX = startPosX + startPosY * Math.Cos(rightAngleRadians);
                double arcY = startPosY + startPosY * Math.Sin(rightAngleRadians);
                ArcSegment arcSegment = new ArcSegment();
                arcSegment.Point = new Point(arcX, arcY);
                arcSegment.Size = new System.Windows.Size(radius, radius);

                NotchFigure.Segments.Add(arcSegment);
                //<LineSegment x:Name="NotchLine2" Point="300,20"/>
                LineSegment NotchLine2= new LineSegment();
                NotchLine2.Point = new Point(startPosX, startPosY);
                NotchFigure.Segments.Add(NotchLine2);

            }
            pthGeometry.Figures.Add(NotchFigure);
            notch.Data = pthGeometry;
            WaferMapCanvas.Children.Add(notch);
        }

        private void DrawCircle()
        {
            double canvasWidth = WaferMapCanvas.Width;
            double canvasHeight = WaferMapCanvas.Height;

            double radius = Math.Min(canvasWidth, canvasHeight) / 2;
            WaferCircle.RadiusX = radius;
            WaferCircle.RadiusY = radius;
            WaferCircle.Center = new Point(canvasWidth / 2, canvasHeight /2 );
            Point leftTop = new Point(0,0);
            _circleCenter.X = leftTop.X + radius;
            _circleCenter.Y = leftTop.Y + radius;
            _circleRadius = radius;
        }

        private void DrawInit()
        {
            double canvasWidth = Math.Min(this.ActualWidth, this.ActualHeight);
            double canvasHeight = Math.Min(this.ActualWidth, this.ActualHeight);
            WaferMapCanvas.Width = canvasWidth;
            WaferMapCanvas.Height = canvasHeight;
            WaferMapCanvas.Background = Brushes.LightGray;
            DrawCircle();
            if(_rows > 50|| _cols > 50)
            {
                DrawGridInsideCircleToGrid(_rows, _cols);
            }
            else
            {
                DrawGridInsideCircleToRect(_rows, _cols);
            }
            DiawSector(NotchDirection.Top);
           
        }

        void DrawUnit(int row, int column,double width,double height)
        {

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
            Point mousePosition = e.GetPosition(WaferMapCanvas);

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

        private void WaferMapCanvas_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var rect = e.Source as Rectangle;
            if (rect == null)
                return;
            var s = rect.Name;
            var re= cellDics[s];
            //rect.Fill = Brushes.Red;
        }
    }
}