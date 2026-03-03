using HandyControl.Controls;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Recipe;
using OpenTK.Compute.OpenCL;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using Point = System.Windows.Point;
using Rect = System.Windows.Rect;
using Size = System.Windows.Size;

namespace JZNB.AOI.Controls.Views.Recipe
{
    /// <summary>
    /// WaferMap.xaml 的交互逻辑
    /// </summary>
    public partial class WaferMap : UserControl
    {
        private int _rows = 20;
        private int _columns = 20;

        //die的真实尺寸 mm
        private double _rectWidth = 5;
        private double _rectHeight = 5;
        private double _waferRadius = 150;
        private double _rectStep = 1;

        private List<WaferDie> _dies = new List<WaferDie>();
        private Ellipse _centerCircle;


        // Notch相关变量
        private Path _notchPath;
        private double _notchAngle = 2; // notch缺口的扇形角度（度）
        private double _notchDepth = 0.5; // notch缺口的深度（格数）
        private double _notchPositionAngle = 90; // notch的位置角度（0=右侧，90=上方，180=左侧，270=下方）
        private bool _showNotch = true;
        private double _notchRadius = 0.5; // notch缺口的半径（格数）
        private Brush _rectFill = Brushes.White;
        private Brush _rectMoveInFill = Brushes.LightYellow;
        private Brush _rectSelectedFill = Brushes.SkyBlue;

        // 多选相关
        private Rectangle _selectionRectangle;
        private Point _selectionStart;
        private bool _isSelecting = false;
        private List<WaferDie> _selectedDies = new List<WaferDie>();

        public List<WaferDie> SelectedDies
        {
            get => _selectedDies;
            set
            {
                if(value != _selectedDies)
                {
                    _selectedDies = value;
     
                }
            }
        }
        private void SetSelectedUnits()
        {
            //同步给依赖属性
            SelectedUnits.Clear();
            ObservableCollection<UnitInfo> units = new ObservableCollection<UnitInfo>();
            foreach (var die in _selectedDies)
            {
                var unit = die.Rectangle.Tag as UnitInfo;
                units.Add(unit);
            }
            SelectedUnits = units;
            SelectedUnit = SelectedUnits.FirstOrDefault();
        }
        #region SelectedUnit 依赖属性
        public static readonly DependencyProperty SelectedUnitProperty =
            DependencyProperty.Register( nameof(SelectedUnit), typeof(UnitInfo), typeof(WaferMap),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnSelectedUnitChanged));
        private static void OnSelectedUnitChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as WaferMap;

            // 可以在这里添加集合变更时的逻辑
            control?.OnSelectedUnitChanged(e.OldValue, e.NewValue);
        }
        private void OnSelectedUnitChanged(object oldValue, object newValue)
        {
            //改变选中Rect的状态（单选场景）
            UnitInfo newUnit = newValue as UnitInfo;
            if (newUnit == null)
            {
                return;
            }
            WaferDie selectedDie = _dies.Find(d => d.Row == newUnit.Row && d.Column == newUnit.Column);
            if (selectedDie != null)
            {
              /*  ClearSelection();
                _selectedDies.Add(selectedDie);
                UpdateSelectionVisuals();*/
            }
        }
        public UnitInfo SelectedUnit
        {
            get { return (UnitInfo)GetValue(SelectedUnitProperty); }
            set { SetValue(SelectedUnitProperty, value); }
        }
        public static readonly DependencyProperty SelectedUnitsProperty =  DependencyProperty.Register(  nameof(SelectedUnits), typeof(ObservableCollection<UnitInfo>),  typeof(WaferMap),
            new FrameworkPropertyMetadata( null,
            FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
            OnSelectedUnitsChanged));
        public ObservableCollection<UnitInfo> SelectedUnits
        {
            get { return (ObservableCollection<UnitInfo>)GetValue(SelectedUnitsProperty); }
            set { SetValue(SelectedUnitsProperty,value); }
        }

        private static void OnSelectedUnitsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as WaferMap;

            // 可以在这里添加集合变更时的逻辑
            control?.OnSelectedUnitsChanged(e.OldValue, e.NewValue);
        }
        private void OnSelectedUnitsChanged(object oldValue, object newValue)
        {
            //改变选中Rect的状态（单选场景）
            var newUnits = newValue as ObservableCollection<UnitInfo>;
            if (newUnits == null)
            {
                return;
            }
            _selectedDies.Clear();
            foreach (var unit in newUnits)
            {
                WaferDie selectedDie = _dies.Find(d => d.Row == unit.Row && d.Column == unit.Column);
                _selectedDies.Add(selectedDie);
            }
            UpdateSelectionVisuals();


        }

        #endregion


        #region DrawWaferMapInfo 依赖属性
        public static readonly DependencyProperty ItemSourceProperty =  DependencyProperty.Register(
                nameof(ItemSource),
                typeof(DrawWaferMapInfo),
                typeof(WaferMap),
                new FrameworkPropertyMetadata(null,FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,OnDrawWaferMapInfoChanged));

        public DrawWaferMapInfo ItemSource
        {
            get { return (DrawWaferMapInfo)GetValue(ItemSourceProperty); }
            set { SetValue(ItemSourceProperty, value); }
        }

        private static void OnDrawWaferMapInfoChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as WaferMap;
            if(control.ItemSource != null)
            {
                // 可以在这里添加集合变更时的逻辑
                control?.DrawWaferMapInfoChanged(e.OldValue, e.NewValue);
            }

        }
        private Dictionary<string,UnitInfo> _activeUnits;
        private void DrawWaferMapInfoChanged(object oldValue, object newValue)
        {
            if(newValue == null)
                //清空
                return;
            _activeUnits = new Dictionary<string, UnitInfo>();

            DrawWaferMapInfo drawWaferMapInfo = newValue as DrawWaferMapInfo;
            foreach(var rowUnit in drawWaferMapInfo.AllUnits)
            {
                foreach(var unit in rowUnit)
                {
                    if(unit.IsActive)
                    {
                        string str = unit.Row+":"+unit.Column;
                        _activeUnits.Add(str, unit);
                    }
                }
            }
            _rows = drawWaferMapInfo.RowCount;
            _columns = drawWaferMapInfo.ColumnCount;
            _rectWidth = drawWaferMapInfo.UnitStep.X;
            _rectHeight = drawWaferMapInfo.UnitStep.Y;
            _rectStep = drawWaferMapInfo.Step;
            _waferRadius = drawWaferMapInfo.WaferRadius;

            _notchAngle = drawWaferMapInfo.DrawNotchInfo.NotchAngle;
            _notchDepth = drawWaferMapInfo.DrawNotchInfo.NotchDepth;
            _notchPositionAngle = drawWaferMapInfo.DrawNotchInfo.NotchPositionAngle;
            _showNotch = drawWaferMapInfo.DrawNotchInfo.ShowNotch;
            _notchRadius = drawWaferMapInfo.DrawNotchInfo.NotchRadius;
            DrawWaferMap();
        }
        #endregion
        public WaferMap()
        {
            InitializeComponent();
            SelectedUnits = new();
            ItemSource = new DrawWaferMapInfo();

            this.Loaded += WaferMapControl_Loaded;

            // 统一在画布上处理鼠标交互：左拖多选、左双击重置缩放、右键取消选中
            // 绑定 Preview 系列事件以便在子元素之前捕获
            mainCanvas.PreviewMouseLeftButtonDown += MainCanvas_PreviewMouseLeftButtonDown;
            mainCanvas.PreviewMouseMove += MainCanvas_PreviewMouseMove;
            mainCanvas.PreviewMouseLeftButtonUp += MainCanvas_PreviewMouseLeftButtonUp;
            mainCanvas.PreviewMouseRightButtonDown += WaferMapCanvas_PreviewMouseRightButtonDown;
            mainCanvas.PreviewMouseRightButtonUp += WaferMapCanvas_PreviewMouseRightButtonUp; ;
            Grid grid = new Grid();
            
        }



        private void DrawNotch()
        {
            double canvasWidth = mainCanvas.ActualWidth;
            double canvasHeight = mainCanvas.ActualHeight;

            if (canvasWidth <= 0 || canvasHeight <= 0) return;



            double centerX = canvasWidth / 2;
            double centerY = canvasHeight / 2;

            double minLength = Math.Min(canvasWidth, canvasHeight);
            double radius = minLength / 2;
            //得到真实半径和图像半径比例
            double radiusSacle = minLength / (_waferRadius * 2);

            //得到矩形图像大小
            double cellWidth = radiusSacle * _rectWidth;
            double cellHeight = radiusSacle * _rectHeight;
            // 计算晶圆半径
            //double waferRadius = radius * Math.Min(cellWidth, cellHeight);

            // 将角度转换为弧度
            double notchAngleRad = _notchAngle * Math.PI / 180.0;
            double notchPositionRad = _notchPositionAngle * Math.PI / 180.0;

            // 计算notch的深度（像素）
            double notchDepthPixels = _notchDepth * Math.Min(cellWidth, cellHeight);

            if (notchDepthPixels > 15)
            {
                notchDepthPixels = 15;
            }
            // 计算notch的起点和终点角度（相对于中心）
            double startAngle = notchPositionRad - notchAngleRad / 2;
            double endAngle = notchPositionRad + notchAngleRad / 2;

            // 计算扇形顶点（晶圆边缘）
            Point notchStart = new Point(
                centerX + radius * Math.Cos(startAngle),
                centerY + radius * Math.Sin(startAngle));

            Point notchEnd = new Point(
                centerX + radius * Math.Cos(endAngle),
                centerY + radius * Math.Sin(endAngle));

            // 计算扇形的尖角点（向内凹陷的顶点）
            // 尖角点位于中心点与notch中心方向的线上
            double centerAngle = notchPositionRad;
            double distanceFromEdge = radius - notchDepthPixels;
            Point notchTip = new Point(
                centerX + distanceFromEdge * Math.Cos(centerAngle),
                centerY + distanceFromEdge * Math.Sin(centerAngle));

            // 创建有角的扇形路径
            PathGeometry notchGeometry = new PathGeometry();
            PathFigure notchFigure = new PathFigure();

            // 起点在扇形的起点
            notchFigure.StartPoint = notchStart;

            // 第一条边到尖角点
            LineSegment lineToTip = new LineSegment
            {
                Point = notchTip
            };
            notchFigure.Segments.Add(lineToTip);

            // 第二条边到扇形的终点
            LineSegment lineToEnd = new LineSegment
            {
                Point = notchEnd
            };
            notchFigure.Segments.Add(lineToEnd);

            // 第三条边沿圆弧回到起点（完成扇形）
            ArcSegment arcBack = new ArcSegment
            {
                Point = notchStart,
                Size = new Size(radius, radius),
                RotationAngle = 0,
                IsLargeArc = false,
                SweepDirection = SweepDirection.Counterclockwise
            };
            notchFigure.Segments.Add(arcBack);

            notchFigure.IsClosed = true;
            notchGeometry.Figures.Add(notchFigure);

            // 创建notch路径
            _notchPath = new Path
            {
                Data = notchGeometry,
                Fill = Brushes.White,
                Stroke = Brushes.Black,
                StrokeThickness = 0.5,

                ToolTip = $"Notch缺口\n角度: {_notchAngle}°\n深度: {_notchDepth}格\n位置: {_notchPositionAngle}°"
            };

            mainCanvas.Children.Add(_notchPath);

            // 添加方向指示器
           // DrawNotchIndicator(centerX, centerY, waferRadius, centerAngle);

            // 添加扇形的边线增强显示
           // DrawNotchEdges(notchStart, notchTip, notchEnd);
        }
        private void DrawNotchEdges(Point start, Point tip, Point end)
        {
            double canvasWidth = mainCanvas.ActualWidth;
            double canvasHeight = mainCanvas.ActualHeight;
            // 绘制notch的边线，使其更加明显
            double radius = Math.Min(canvasWidth, canvasHeight) / 2;

            // 起点到尖角的边线
            Line edge1 = new Line
            {
                X1 = start.X,
                Y1 = start.Y,
                X2 = tip.X,
                Y2 = tip.Y,
                Stroke = Brushes.Red,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 4, 2 }
            };

            // 尖角到终点的边线
            Line edge2 = new Line
            {
                X1 = tip.X,
                Y1 = tip.Y,
                X2 = end.X,
                Y2 = end.Y,
                Stroke = Brushes.Red,
                StrokeThickness = 2,
                StrokeDashArray = new DoubleCollection { 4, 2 }
            };

            // 起点到终点的弧线
            Path arcPath = new Path
            {
                Stroke = Brushes.Red,
                StrokeThickness = 1,
                StrokeDashArray = new DoubleCollection { 2, 2 }
            };

            // 创建弧线几何
            PathGeometry arcGeometry = new PathGeometry();
            PathFigure arcFigure = new PathFigure
            {
                StartPoint = start,
                IsClosed = false
            };

            ArcSegment arc = new ArcSegment
            {
                Point = end,
                Size = new Size(radius * Math.Min(mainCanvas.ActualWidth / _columns,
                    mainCanvas.ActualHeight / _rows),
                    radius * Math.Min(mainCanvas.ActualWidth / _columns,
                    mainCanvas.ActualHeight / _rows)),
                RotationAngle = 0,
                IsLargeArc = false,
                SweepDirection = SweepDirection.Counterclockwise
            };

            arcFigure.Segments.Add(arc);
            arcGeometry.Figures.Add(arcFigure);
            arcPath.Data = arcGeometry;

            mainCanvas.Children.Add(edge1);
            mainCanvas.Children.Add(edge2);
            mainCanvas.Children.Add(arcPath);
        }

        private string GetDirectionText(double angle)
        {
            // 标准化角度到0-360
            angle = ((angle % 360) + 360) % 360;

            if (angle >= 337.5 || angle < 22.5) return "→"; // 右
            if (angle >= 22.5 && angle < 67.5) return "↘"; // 右下
            if (angle >= 67.5 && angle < 112.5) return "↓"; // 下
            if (angle >= 112.5 && angle < 157.5) return "↙"; // 左下
            if (angle >= 157.5 && angle < 202.5) return "←"; // 左
            if (angle >= 202.5 && angle < 247.5) return "↖"; // 左上
            if (angle >= 247.5 && angle < 292.5) return "↑"; // 上
            if (angle >= 292.5 && angle < 337.5) return "↗"; // 右上

            return "●";
        }

        // 公开方法用于控制notch
        public void SetNotchPosition(double angle)
        {
            _notchPositionAngle = angle;
            RefreshNotch();
        }

        public void SetNotchAngle(double angle)
        {
            _notchAngle = Math.Max(5, Math.Min(90, angle)); // 限制角度范围5-90度
            RefreshNotch();
        }

        public void SetNotchRadius(double radius)
        {
            _notchRadius = Math.Max(1, Math.Min(10, radius)); // 限制半径范围1-10格
            RefreshNotch();
        }

        private void RefreshNotch()
        {
            if (_rows > 0 && _columns > 0)
            {
                // 重新绘制所有内容
                DrawWaferMap();
                //DrawNotch();
            }
        }

        private void WaferMapControl_Loaded(object sender, RoutedEventArgs e)
        {
            //Initialize(0, 0, _rectWidth, _rectHeight, _waferRadius);
        }

        public void Initialize(int rows, int columns, double rectWidth, double rectHeight, double circleRadius)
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
            for (int row = 1; row <= _rows; row++)
            {
                for (int col = 1; col <= _columns; col++)
                {
                    string unitName = row + ":" + col;
      
                    double x = (col - 1) * cellWidth;
                    double y = (row - 1) * cellHeight;

                    Point point = new Point(x, y);
                    poss.Add(point);

        
                    // 创建矩形
                    Rectangle rect = new Rectangle
                    {
                        Width = cellWidth - 1,
                        Height = cellHeight - 1,
                        Stroke = Brushes.LightGray,
                        StrokeThickness = 0.5,
                        Fill = _rectFill,
                        
                    };
                    if (!_activeUnits.ContainsKey(unitName))
                    {
                        rect.IsEnabled = false;
                        rect.Fill = Brushes.Black;
                    }
                    else
                    {
                        rect.Tag = _activeUnits[unitName];
                    }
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
                Stroke = Brushes.Black,
                StrokeThickness = 1,
                Fill = Brushes.Black
            };

            Canvas.SetLeft(_centerCircle, centerX - _centerCircle.Width / 2);
            Canvas.SetTop(_centerCircle, centerY - _centerCircle.Height / 2);
            mainCanvas.Children.Add(_centerCircle);

            double offsetX = 0;
            double offsetY = 0;
            //计算中心点
            if (poss.Count != 0)
            {
                var rectFirst = poss.First();
                var rectLast = poss.Last();
                var rectsCenter = new Point(rectFirst.X + (rectLast.X - rectFirst.X + cellWidth) / 2, rectFirst.Y + (rectLast.Y - rectFirst.Y + cellHeight) / 2);
                offsetX = centerX - rectsCenter.X;
                offsetY = centerY - rectsCenter.Y;
            }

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
            var c = rects;
            DrawNotch();
            //DiawSector(NotchDirection.Top);
        }

        private Path _notch;

        private void DiawSector(NotchDirection notchType)
        {
            //Path path = new Path();
            if (_notch != null)
            {
                mainCanvas.Children.Remove(_notch);
            }
            double canvasWidth = mainCanvas.ActualWidth;
            double canvasHeight = mainCanvas.ActualHeight;
          
            // 计算圆心的位置（画布中心）
            double centerX = canvasWidth / 2;
            double centerY = canvasHeight / 2;
            Point center = new Point(centerX, centerY);

            //根据长款宽最小值得到圆形的半径
            double minLength = Math.Min(canvasWidth, canvasHeight);
            double radius = minLength / 2;
            //得到真实半径和图像半径比例
            double radiusSacle = minLength / (_waferRadius * 2);

            //得到矩形图像大小
            double cellWidth = radiusSacle * _rectWidth;
            double cellHeight = radiusSacle * _rectHeight;
            Path notch = new Path();
            _notch = notch;
            notch.StrokeThickness = 1;
            notch.Stroke = Brushes.Black;
            notch.Fill = Brushes.AliceBlue;
            var pthGeometry = new PathGeometry();
            PathFigure NotchFigure = new PathFigure();
            if (notchType == NotchDirection.Top)
            {
                double startPosX = center.X;
                double baseY = center.Y - radius;
                double detaY = radius / 15;
                double startPosY =0;
                if (detaY > cellHeight)
                {
                    
                    startPosY = baseY + cellHeight / 2;

                }
                else
                {
                    startPosY = baseY + detaY;
                }
                if (detaY > radius / 15)
                {
                    startPosY = radius / 15;
                }
                NotchFigure.StartPoint = new Point(startPosX, startPosY);
                double rightAngleRadians = 300 * Math.PI / 180.0;
                double leftAngleRadians = 260 * Math.PI / 180.0;
                // <LineSegment x:Name="NotchLine1" Point="290,2"/>
                double clx = Math.Cos(leftAngleRadians);
                double cly = Math.Sin(leftAngleRadians);
             
                double dlx = detaY * clx;
                double dly = detaY * cly;
                double line1X = startPosX + dlx;
                double line1Y = startPosY + dly;
                LineSegment NotchLine1 = new LineSegment();
                NotchLine1.Point = new Point(line1X, line1Y);
                NotchFigure.Segments.Add(NotchLine1);
                //<ArcSegment x:Name="NotchArc" Point="310,2" Size="280,600" SweepDirection="Clockwise" IsLargeArc="False" />
                double arcX = startPosX + detaY * Math.Cos(rightAngleRadians);
                double arcY = startPosY + detaY * Math.Sin(rightAngleRadians);
                ArcSegment arcSegment = new ArcSegment();
                arcSegment.Point = new Point(arcX, arcY);
                arcSegment.Size = new System.Windows.Size(radius, radius);

                //NotchFigure.Segments.Add(arcSegment);

                //<LineSegment x:Name="NotchLine2" Point="300,20"/>
                LineSegment NotchLine2 = new LineSegment();
                NotchLine2.Point = new Point(startPosX, startPosY);
                //NotchFigure.Segments.Add(NotchLine2);

            }
            pthGeometry.Figures.Add(NotchFigure);
            notch.Data = pthGeometry;
            mainCanvas.Children.Add(notch);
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
                //  SelectedRetChanged(rect);

                // 更新选择视觉效果
                UpdateSelectionVisuals();
            }
        }

        private void SelectedRetChanged(Rectangle rect)
        {
            // 查找对应的Die
            WaferDie selectedDie = _dies.Find(d => d.Rectangle == rect);
              
            if (selectedDie != null)
            {
                if(lastSelectedDie == selectedDie)
                {
                    return;
                }
                if (lastSelectedDie != null)
                {
                    lastSelectedDie.Rectangle.Fill = _rectFill;

        
                }
                // 触发选中事件
                selectedDie.Rectangle.Fill = _rectSelectedFill;
                ChangeSelectedUnit(selectedDie);
            }
            lastSelectedDie = selectedDie;
        }

        private void ChangeSelectedUnit(WaferDie die)
        {
            if (die != null)
            {
                UnitInfo selectedUnit = null; 
                foreach (var item in ItemSource.AllUnits)
                {
                    selectedUnit = item.Where(u=> u.Row == die.Row && u.Column == die.Column).FirstOrDefault();
                    if (selectedUnit != null)
                    {
                        break;
                    }
                }

                if (selectedUnit != null)
                {
                    SelectedUnit = selectedUnit;
                }
            }
        }
        private void Rect_MouseEnter(object sender, MouseEventArgs e)
        {
            if (sender is Rectangle rect && rect.Fill != Brushes.LightBlue)
            {
                var selectedRects = _selectedDies.Select(x => x.Rectangle);
                if (!selectedRects.Contains(rect))
                {
                    rect.Fill = _rectMoveInFill;
                }
                else
                {
                    rect.Fill = _rectSelectedFill;
                }

            }

        }

        private void Rect_MouseLeave(object sender, MouseEventArgs e)
        {
            if (sender is Rectangle rect && rect.Fill != Brushes.LightBlue)
            {
                var selectedRects = _selectedDies.Select(x => x.Rectangle);
                if (!selectedRects.Contains(rect))
                {
                    rect.Fill = _rectFill;
                }
                else
                {   
                    rect.Fill = _rectSelectedFill;
                }
            }
        }

        /*private void OnDieSelected(WaferDie die)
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
        }*/
        private void MainCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_rows > 0 && _columns > 0)
            {
                DrawWaferMap();
            }
        }


        private void ResetScale()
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

        // 鼠标左键按下，在画布上开始选择区域
        private void MainCanvas_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                _isSelecting = true;
                _selectionStart = e.GetPosition(mainCanvas);

                // 创建选择矩形并添加到画布
                _selectionRectangle = new Rectangle
                {
                    Stroke = Brushes.Blue,
                    StrokeThickness = 1,
                    Fill = new SolidColorBrush(Color.FromArgb(64, 173, 216, 230)),
                    Visibility = Visibility.Visible
                };
                Canvas.SetLeft(_selectionRectangle, _selectionStart.X);
                Canvas.SetTop(_selectionRectangle, _selectionStart.Y);
                mainCanvas.Children.Add(_selectionRectangle);

                // 捕获鼠标事件
                Mouse.Capture(mainCanvas);
            }
        }

        // 鼠标移动，更新选择区域
        private void MainCanvas_PreviewMouseMove(object sender, MouseEventArgs e)
        {
            if (_isSelecting && _selectionRectangle != null)
            {
                Point currentPosition = e.GetPosition(mainCanvas);

                // 计算矩形区域的坐标和大小
                double x = Math.Min(currentPosition.X, _selectionStart.X);
                double y = Math.Min(currentPosition.Y, _selectionStart.Y);
                double width = Math.Abs(currentPosition.X - _selectionStart.X);
                double height = Math.Abs(currentPosition.Y - _selectionStart.Y);

                // 更新选择矩形的位置和大小
                Canvas.SetLeft(_selectionRectangle, x);
                Canvas.SetTop(_selectionRectangle, y);
                _selectionRectangle.Width = width;
                _selectionRectangle.Height = height;
            }
        }

        // 鼠标左键抬起，完成选择
        private void MainCanvas_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isSelecting)
            {
                _isSelecting = false;

                // 释放鼠标捕获
                Mouse.Capture(null);

                if (_selectionRectangle != null)
                {
                    // 获取选择区域
                    Rect selectionRect = new Rect(
                        Canvas.GetLeft(_selectionRectangle),
                        Canvas.GetTop(_selectionRectangle),
                        _selectionRectangle.Width,
                        _selectionRectangle.Height);
                    foreach(var rect in mainCanvas.Children)
                    {
                        if(rect.GetType() != typeof(Rectangle))
                        {
                            continue;
                        }
                        if(rect == _selectionRectangle)
                        {
                            continue;
                        }
                        var r = rect as Rectangle;
                        Rect rect1 = new Rect(Canvas.GetLeft(r), Canvas.GetTop(r), r.Width, r.Height);
                        if(selectionRect.IntersectsWith(rect1))
                        {
                            if(r.Tag != null)
                            {
                                AddSeletcedDie(r);
                            }
                        }
                        
                        

                    }

                    // 更新选择视觉效果
                    UpdateSelectionVisuals();

                    // 移除选择矩形
                    mainCanvas.Children.Remove(_selectionRectangle);
                    _selectionRectangle = null;
                }
            }
        }
        private void AddSeletcedDie(Rectangle rect)
        {
            try
            {
                UnitInfo unit = rect.Tag as UnitInfo;
                WaferDie die = _dies.Find(d => d.Row == unit.Row && d.Column == unit.Column);
                if(die != null)
                {
                    if(!_selectedDies.Contains(die))
                    {
                        SelectedDies.Add(die);
                        SetSelectedUnits();
                    }
                
                }

            }
            catch(Exception e)
            {

            }
        }
        // 更新选中的晶元列表
        private void UpdateSelectedDies(int startRow, int endRow, int startCol, int endCol)
        {
            _selectedDies.Clear();

            for (int row = startRow; row <= endRow; row++)
            {
                for (int col = startCol; col <= endCol; col++)
                {
                    string unitName = row + ":" + col;
                    if (_activeUnits.ContainsKey(unitName))
                    {
                        WaferDie die = _dies.Find(d => d.Row == row && d.Column == col);
                        if (die != null)
                        {
                            _selectedDies.Add(die);
                        }
                    }
                }
            }
        }

        private void WaferMapCanvas_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                _isSelecting = true;
                _selectionStart = e.GetPosition(mainCanvas);

                // 创建选择矩形并添加到画布
                _selectionRectangle = new Rectangle
                {
                    Stroke = Brushes.Blue,
                    StrokeThickness = 1,
                    Fill = new SolidColorBrush(Color.FromArgb(64, 173, 216, 230)),
                    Visibility = Visibility.Visible
                };
                Canvas.SetLeft(_selectionRectangle, _selectionStart.X);
                Canvas.SetTop(_selectionRectangle, _selectionStart.Y);
                mainCanvas.Children.Add(_selectionRectangle);

                // 捕获鼠标事件
                Mouse.Capture(mainCanvas);
            }
        }
        private void WaferMapCanvas_PreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_isSelecting)
            {
                _isSelecting = false;

                // 释放鼠标捕获
                Mouse.Capture(null);

                if (_selectionRectangle != null)
                {
                    // 获取选择区域
                    Rect selectionRect = new Rect(
                        Canvas.GetLeft(_selectionRectangle),
                        Canvas.GetTop(_selectionRectangle),
                        _selectionRectangle.Width,
                        _selectionRectangle.Height);
                    // 移除选择矩形
                    mainCanvas.Children.Remove(_selectionRectangle);
                    foreach (var rect in mainCanvas.Children)
                    {
                        if (rect.GetType() != typeof(Rectangle))
                        {
                            continue;
                        }
                        if (rect == _selectionRectangle)
                        {
                            continue;
                        }
                        var r = rect as Rectangle;
                        Rect rect1 = new Rect(Canvas.GetLeft(r), Canvas.GetTop(r), r.Width, r.Height);
                        if (selectionRect.IntersectsWith(rect1))
                        {
                            if (r.Tag != null)
                            {
                                RemoveSeletcedDie(r);
                            }
                        }
                    }
                    // 更新选择视觉效果
                    UpdateSelectionVisuals();

               
                    _selectionRectangle = null;
                }
                else
                {

                }
            }
            else
            {

            }


        }
        private void RemoveSeletcedDie(Rectangle rect)
        {
            try
            {
                UnitInfo unit = rect.Tag as UnitInfo;
                WaferDie die = _dies.Find(d => d.Row == unit.Row && d.Column == unit.Column);
                if (die != null)
                {
                    if (_selectedDies.Contains(die))
                    {
                        SelectedDies.Remove(die);
                        SetSelectedUnits();
                    }

                }

            }
            catch (Exception e)
            {

            }
        }


        // 更新选择视觉效果
        private void UpdateSelectionVisuals()
        {
            foreach (var die in _dies)
            {
                if (_selectedDies.Contains(die))
                {
                    die.Rectangle.Fill = _rectSelectedFill;
                }
                else
                {
                    if (die.Rectangle.Tag != null)
                    {
                        die.Rectangle.Fill = _rectFill;
                    }
                    else
                    {
                       
                    }
                }
            }
        }

        // 清除当前选择
        private void ClearSelection()
        {
            foreach (var die in _selectedDies)
            {
                die.Rectangle.Fill = _rectFill;
            }
            _selectedDies.Clear();
        }
    }

    public enum NotchDirection
    {
        Unknown = -1,
        Top = 90,
        Bottom = 270,
        Left = 180,
        Right = 0
    };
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
