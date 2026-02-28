using JZNB.AOI.Model.Recipe;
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

namespace JZNB.AOI.Controls.Views.Map
{
    /// <summary>
    /// DieShiftMapUC.xaml 的交互逻辑
    /// </summary>
    public partial class DieShiftMapUC : UserControl
    {
        #region Dependency Properties

        public static readonly DependencyProperty WaferDiameterProperty =
            DependencyProperty.Register("WaferDiameter", typeof(double), typeof(DieShiftMapUC),
                new PropertyMetadata(300.0, OnWaferParametersChanged)); // 默认直径300

        public static readonly DependencyProperty RowsProperty =
            DependencyProperty.Register("Rows", typeof(int), typeof(DieShiftMapUC),
                new PropertyMetadata(20, OnWaferParametersChanged));

        public static readonly DependencyProperty ColumnsProperty =
            DependencyProperty.Register("Columns", typeof(int), typeof(DieShiftMapUC),
                new PropertyMetadata(20, OnWaferParametersChanged));

        public static readonly DependencyProperty DieWidthProperty =
            DependencyProperty.Register("DieWidth", typeof(double), typeof(DieShiftMapUC),
                new PropertyMetadata(10.0, OnWaferParametersChanged));

        public static readonly DependencyProperty DieHeightProperty =
            DependencyProperty.Register("DieHeight", typeof(double), typeof(DieShiftMapUC),
                new PropertyMetadata(10.0, OnWaferParametersChanged));

        // 放大倍数：默认放大一倍（1.8）
        public static readonly DependencyProperty ZoomFactorProperty =
            DependencyProperty.Register("ZoomFactor", typeof(double), typeof(DieShiftMapUC),
                new PropertyMetadata(1.8, OnZoomFactorChanged));

        // X轴方向：true=向右为正（默认），false=向左为正
        public static readonly DependencyProperty XAxisRightPositiveProperty =
            DependencyProperty.Register("XAxisRightPositive", typeof(bool), typeof(DieShiftMapUC),
                new PropertyMetadata(true, OnAxisDirectionChanged));

        // Y轴方向：true=向上为正（默认），false=向下为正
        public static readonly DependencyProperty YAxisUpPositiveProperty =
            DependencyProperty.Register("YAxisUpPositive", typeof(bool), typeof(DieShiftMapUC),
                new PropertyMetadata(true, OnAxisDirectionChanged));

        #endregion

        #region Properties

        public double WaferDiameter
        {
            get => (double)GetValue(WaferDiameterProperty);
            set => SetValue(WaferDiameterProperty, value);
        }

        public int Rows
        {
            get => (int)GetValue(RowsProperty);
            set => SetValue(RowsProperty, value);
        }

        public int Columns
        {
            get => (int)GetValue(ColumnsProperty);
            set => SetValue(ColumnsProperty, value);
        }

        public double DieWidth
        {
            get => (double)GetValue(DieWidthProperty);
            set => SetValue(DieWidthProperty, value);
        }

        public double DieHeight
        {
            get => (double)GetValue(DieHeightProperty);
            set => SetValue(DieHeightProperty, value);
        }

        /// <summary>
        /// 放大倍数：默认放大一倍（1.8）
        /// </summary>
        public double ZoomFactor
        {
            get => (double)GetValue(ZoomFactorProperty);
            set => SetValue(ZoomFactorProperty, value);
        }

        /// <summary>
        /// X轴方向：true=向右为正（默认），false=向左为正
        /// </summary>
        public bool XAxisRightPositive
        {
            get => (bool)GetValue(XAxisRightPositiveProperty);
            set => SetValue(XAxisRightPositiveProperty, value);
        }

        /// <summary>
        /// Y轴方向：true=向上为正（默认），false=向下为正
        /// </summary>
        public bool YAxisUpPositive
        {
            get => (bool)GetValue(YAxisUpPositiveProperty);
            set => SetValue(YAxisUpPositiveProperty, value);
        }

        #endregion

        #region Private Fields

        // 颜色定义 - 根据比例
        private static readonly SolidColorBrush GreenBrush = Brushes.Green;      // <60%
        private static readonly SolidColorBrush BlueBrush = Brushes.Blue;        // [60%,80%)
        private static readonly SolidColorBrush PurpleBrush = Brushes.Purple;    // [80%,100%)
        private static readonly SolidColorBrush RedBrush = Brushes.Red;          // >100%
        private static readonly SolidColorBrush GrayBrush = Brushes.Gray;        // 零偏移
        private static readonly SolidColorBrush LightBlueBrush = new SolidColorBrush(Color.FromArgb(100, 173, 216, 230)); // 无数据

        // 坐标轴颜色
        private static readonly SolidColorBrush AxisBrush = Brushes.DarkGray;
        private static readonly SolidColorBrush TickBrush = new SolidColorBrush(Color.FromArgb(180, 100, 100, 100));
        private static readonly SolidColorBrush TickLabelBrush = new SolidColorBrush(Color.FromArgb(200, 50, 50, 50));

        // 箭头参数
        private const double ArrowScale = 25.0; // 箭头缩放系数
        private const double MinArrowLength = 0;
        private const double MaxArrowLength = 30;

        // 布局参数
        private Point _center;
        private double _radius; // 实际晶圆半径（考虑放大倍数）
        private double _displayRadius; // 显示半径（(晶圆直径+50)*放大系数）
        private double _spacingX;
        private double _spacingY;
        private double _dieDiagonalLength = 0; // Die对角线长度

        // 数据存储
        private Dictionary<(int, int), DieShiftUnitResultInfo> _dieData = new Dictionary<(int, int), DieShiftUnitResultInfo>();
        private Dictionary<(int, int), Canvas> _arrowElements = new Dictionary<(int, int), Canvas>();
        private bool _isInitialized = false;

        #endregion

        #region Constructor

        public DieShiftMapUC()
        {
            InitializeComponent();           
        }

        #endregion

        #region Event Handlers

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            InitializeControl();
            GenerateTestData();
        }

        private static void OnWaferParametersChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (DieShiftMapUC)d;
            if (control._isInitialized)
            {
                control.RedrawAll();
            }
        }

        private static void OnZoomFactorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (DieShiftMapUC)d;
            if (control._isInitialized)
            {
                control.RedrawAll();
            }
        }

        private static void OnAxisDirectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (DieShiftMapUC)d;
            if (control._isInitialized)
            {
                control.RedrawAll();
            }
        }

        #endregion

        #region Initialization

        private void InitializeControl()
        {
            if (ActualWidth <= 0 || ActualHeight <= 0)
                return;

            CalculateLayout();
            CalculateDieDiagonalLength();
            DrawWaferOutline();
            DrawCoordinateAxes();  // 绘制带刻度的坐标轴
            DrawAllDataArrows();  // 绘制箭头（在上层）
            _isInitialized = true;
        }

        private void CalculateLayout()
        {
            double canvasWidth = ActualWidth;
            double canvasHeight = ActualHeight;

            double margin = 20;
            double availableWidth = canvasWidth - 2 * margin;
            double availableHeight = canvasHeight - 2 * margin;

            // 使用可用区域的最小值作为绘制尺寸
            double drawSize = Math.Min(availableWidth, availableHeight);

            // 画的圆的直径应该是（晶圆直径+50）*放大系数
            double displayDiameter = (WaferDiameter + 50) * ZoomFactor;
            _displayRadius = Math.Min(drawSize / 2, displayDiameter / 2);
            
            // 实际晶圆半径（考虑放大倍数）
            _radius = (WaferDiameter * ZoomFactor) / 2;
            
            // 中心点应该是Canvas的中心
            _center = new Point(canvasWidth / 2, canvasHeight / 2);

            _spacingX = (2 * _displayRadius) / Columns;
            _spacingY = (2 * _displayRadius) / Rows;
        }

        private void CalculateDieDiagonalLength()
        {
            _dieDiagonalLength = Math.Sqrt(DieWidth * DieWidth + DieHeight * DieHeight);
        }

        private void RedrawAll()
        {
            MainCanvas.Children.Clear();
            _arrowElements.Clear();

            CalculateLayout();
            CalculateDieDiagonalLength();
            DrawWaferOutline();
            DrawCoordinateAxes();  // 绘制带刻度的坐标轴
            DrawAllDataArrows();  // 绘制箭头（在上层）
        }

        #endregion

        #region Drawing Methods

        /// <summary>
        /// 绘制带刻度的坐标轴（超过晶圆边界）
        /// </summary>
        private void DrawCoordinateAxes()
        {
            // 计算坐标轴延伸长度：显示半径 + Die宽度
            double axisExtension = Math.Max(DieWidth, DieHeight) + 10; // 额外增加25像素
            double axisLength = _displayRadius + axisExtension;
            
            // 1. 绘制X轴
            double xStart, xEnd;
            PointCollection xArrowPoints;
            
            if (XAxisRightPositive)
            {
                // 向右为正：箭头在右侧
                xStart = _center.X - axisLength;
                xEnd = _center.X + axisLength;
                xArrowPoints = new PointCollection
                {
                    new Point(_center.X + axisLength - 12, _center.Y - 6),
                    new Point(_center.X + axisLength, _center.Y),
                    new Point(_center.X + axisLength - 12, _center.Y + 6)
                };
            }
            else
            {
                // 向左为正：箭头在左侧
                xStart = _center.X + axisLength;
                xEnd = _center.X - axisLength;
                xArrowPoints = new PointCollection
                {
                    new Point(_center.X - axisLength + 12, _center.Y - 6),
                    new Point(_center.X - axisLength, _center.Y),
                    new Point(_center.X - axisLength + 12, _center.Y + 6)
                };
            }
            
            var xAxis = new Line
            {
                X1 = xStart,
                Y1 = _center.Y,
                X2 = xEnd,
                Y2 = _center.Y,
                Stroke = AxisBrush,
                StrokeThickness = 1.5
            };
            
            // X轴箭头
            var xArrow = new Polygon
            {
                Points = xArrowPoints,
                Fill = AxisBrush,
                Stroke = AxisBrush
            };
            
            // X轴标签位置
            var xLabel = new TextBlock
            {
                Text = "Stage_X",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = AxisBrush,
                Background = Brushes.White,
                Padding = new Thickness(2)
            };
            
            if (XAxisRightPositive)
            {
                // 标签在右侧
                Canvas.SetLeft(xLabel, _center.X + axisLength + 5);
            }
            else
            {
                // 标签在左侧
                Canvas.SetLeft(xLabel, _center.X - axisLength - 20);
            }
            Canvas.SetTop(xLabel, _center.Y - 15);
            
            // 2. 绘制Y轴
            double yStart, yEnd;
            PointCollection yArrowPoints;
            
            if (YAxisUpPositive)
            {
                // 向上为正：箭头在上方
                yStart = _center.Y + axisLength;
                yEnd = _center.Y - axisLength;
                yArrowPoints = new PointCollection
                {
                    new Point(_center.X - 6, _center.Y - axisLength + 12),
                    new Point(_center.X, _center.Y - axisLength),
                    new Point(_center.X + 6, _center.Y - axisLength + 12)
                };
            }
            else
            {
                // 向下为正：箭头在下方
                yStart = _center.Y - axisLength;
                yEnd = _center.Y + axisLength;
                yArrowPoints = new PointCollection
                {
                    new Point(_center.X - 6, _center.Y + axisLength - 12),
                    new Point(_center.X, _center.Y + axisLength),
                    new Point(_center.X + 6, _center.Y + axisLength - 12)
                };
            }
            
            var yAxis = new Line
            {
                X1 = _center.X,
                Y1 = yStart,
                X2 = _center.X,
                Y2 = yEnd,
                Stroke = AxisBrush,
                StrokeThickness = 1.5
            };
            
            // Y轴箭头
            var yArrow = new Polygon
            {
                Points = yArrowPoints,
                Fill = AxisBrush,
                Stroke = AxisBrush
            };
            
            // Y轴标签位置
            var yLabel = new TextBlock
            {
                Text = "Stage_Y",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = AxisBrush,
                Background = Brushes.White,
                Padding = new Thickness(2)
            };
            Canvas.SetLeft(yLabel, _center.X + 5);
            
            if (YAxisUpPositive)
            {
                // 标签在上方
                Canvas.SetTop(yLabel, _center.Y - axisLength - 15);
            }
            else
            {
                // 标签在下方
                Canvas.SetTop(yLabel, _center.Y + axisLength + 5);
            }
            
            // 3. 绘制刻度线和标签（刻度以25为单位，不需要次刻度线）
            DrawTickMarks(axisLength);
            
            // 4. 添加到画布
            MainCanvas.Children.Add(xAxis);
            MainCanvas.Children.Add(xArrow);
            MainCanvas.Children.Add(xLabel);
            
            MainCanvas.Children.Add(yAxis);
            MainCanvas.Children.Add(yArrow);
            MainCanvas.Children.Add(yLabel);
        }

        /// <summary>
        /// 绘制刻度线和刻度标签
        /// X轴刻度线在上方，文字在下方
        /// Y轴刻度线在左侧，文字在右侧
        /// 正数不显示"+"号，只显示数字
        /// 刻度以25为单位，不需要次刻度线
        /// 多画一个刻度线（延伸到晶圆外25像素）
        /// </summary>
        private void DrawTickMarks(double axisLength)
        {
            // 刻度以25为单位，考虑放大倍数
            double tickInterval = 25.0 * ZoomFactor;
            
            // 计算显示的刻度数量（显示到晶圆边缘，再额外多一个刻度）
            int tickCount = (int)(_displayRadius / tickInterval); 
            
            // 绘制X轴刻度
            for (int i = 1; i <= tickCount; i++)
            {
                double xPosRight = _center.X + (i * tickInterval);
                double xPosLeft = _center.X - (i * tickInterval);
                
                // 根据X轴方向决定正负号
                // 正数不显示"+"号，只显示数字（显示实际物理值，不是放大后的值）
                double actualValue = i * 25; // 实际物理值
                string rightLabel = XAxisRightPositive ? $"{actualValue:F0}" : $"-{actualValue:F0}";
                string leftLabel = XAxisRightPositive ? $"-{actualValue:F0}" : $"{actualValue:F0}";
                
                // 右侧刻度线（显示在X轴上方）
                var rightTick = new Line
                {
                    X1 = xPosRight,
                    Y1 = _center.Y,        // 从X轴开始
                    X2 = xPosRight,
                    Y2 = _center.Y - 12,   // 向上延伸
                    Stroke = TickBrush,
                    StrokeThickness = 1.2
                };
                
                // 右侧刻度标签（显示在X轴下方）
                var rightTickLabel = new TextBlock
                {
                    Text = rightLabel,
                    FontSize = 9,
                    FontWeight = FontWeights.Bold,
                    Foreground = TickLabelBrush,
                    Background = Brushes.White,
                    Padding = new Thickness(2),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Canvas.SetLeft(rightTickLabel, xPosRight - 10);
                Canvas.SetTop(rightTickLabel, _center.Y + 5); // 在X轴下方
                
                // 左侧刻度线（显示在X轴上方）
                var leftTick = new Line
                {
                    X1 = xPosLeft,
                    Y1 = _center.Y,        // 从X轴开始
                    X2 = xPosLeft,
                    Y2 = _center.Y - 12,   // 向上延伸
                    Stroke = TickBrush,
                    StrokeThickness = 1.2
                };
                
                // 左侧刻度标签（显示在X轴下方）
                var leftTickLabel = new TextBlock
                {
                    Text = leftLabel,
                    FontSize = 9,
                    FontWeight = FontWeights.Bold,
                    Foreground = TickLabelBrush,
                    Background = Brushes.White,
                    Padding = new Thickness(2),
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Canvas.SetLeft(leftTickLabel, xPosLeft - 10);
                Canvas.SetTop(leftTickLabel, _center.Y + 5); // 在X轴下方
                
                MainCanvas.Children.Add(rightTick);
                MainCanvas.Children.Add(rightTickLabel);
                MainCanvas.Children.Add(leftTick);
                MainCanvas.Children.Add(leftTickLabel);
            }
            
            // 绘制Y轴刻度
            for (int i = 1; i <= tickCount; i++)
            {
                double yPosUp = _center.Y - (i * tickInterval);
                double yPosDown = _center.Y + (i * tickInterval);
                
                // 根据Y轴方向决定正负号
                // 正数不显示"+"号，只显示数字（显示实际物理值，不是放大后的值）
                double actualValue = i * 25; // 实际物理值
                string upLabel = YAxisUpPositive ? $"{actualValue:F0}" : $"-{actualValue:F0}";
                string downLabel = YAxisUpPositive ? $"-{actualValue:F0}" : $"{actualValue:F0}";
                
                // 上方刻度线（显示在Y轴左侧）
                var upTick = new Line
                {
                    X1 = _center.X,        // 从Y轴开始
                    Y1 = yPosUp,
                    X2 = _center.X - 12,   // 向左延伸
                    Y2 = yPosUp,
                    Stroke = TickBrush,
                    StrokeThickness = 1.2
                };
                
                // 上方刻度标签（显示在Y轴右侧）
                var upTickLabel = new TextBlock
                {
                    Text = upLabel,
                    FontSize = 9,
                    FontWeight = FontWeights.Bold,
                    Foreground = TickLabelBrush,
                    Background = Brushes.White,
                    Padding = new Thickness(2),
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                Canvas.SetLeft(upTickLabel, _center.X + 5); // 在Y轴右侧
                Canvas.SetTop(upTickLabel, yPosUp - 8);
                
                // 下方刻度线（显示在Y轴左侧）
                var downTick = new Line
                {
                    X1 = _center.X,        // 从Y轴开始
                    Y1 = yPosDown,
                    X2 = _center.X - 12,   // 向左延伸
                    Y2 = yPosDown,
                    Stroke = TickBrush,
                    StrokeThickness = 1.2
                };
                
                // 下方刻度标签（显示在Y轴右侧）
                var downTickLabel = new TextBlock
                {
                    Text = downLabel,
                    FontSize = 9,
                    FontWeight = FontWeights.Bold,
                    Foreground = TickLabelBrush,
                    Background = Brushes.White,
                    Padding = new Thickness(2),
                    HorizontalAlignment = HorizontalAlignment.Left
                };
                Canvas.SetLeft(downTickLabel, _center.X + 5); // 在Y轴右侧
                Canvas.SetTop(downTickLabel, yPosDown - 8);
                
                MainCanvas.Children.Add(upTick);
                MainCanvas.Children.Add(upTickLabel);
                MainCanvas.Children.Add(downTick);
                MainCanvas.Children.Add(downTickLabel);
            }
            
            // 绘制原点刻度标签（放在X轴下方、Y轴右侧的交点处）
            var originLabel = new TextBlock
            {
                Text = "0",
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.DarkRed,
                Background = Brushes.White,
                Padding = new Thickness(2),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            Canvas.SetLeft(originLabel, _center.X + 5);  // Y轴右侧
            Canvas.SetTop(originLabel, _center.Y + 5);   // X轴下方
            MainCanvas.Children.Add(originLabel);
        }

        private void DrawWaferOutline()
        {
            // 绘制晶圆轮廓（直径=(晶圆直径+50)*放大系数）
            var circle = new Ellipse
            {
                Width = _displayRadius * 2,
                Height = _displayRadius * 2,
                Stroke = Brushes.LightGray,
                StrokeThickness = 1.5,
                Fill = Brushes.Transparent
            };

            Canvas.SetLeft(circle, _center.X - _displayRadius);
            Canvas.SetTop(circle, _center.Y - _displayRadius);
            MainCanvas.Children.Add(circle);
        }

        private Point GetDieCenter(int row, int col)
        {
            double startX = _center.X - _displayRadius;  // 使用 _displayRadius
            double startY = _center.Y - _displayRadius;  // 使用 _displayRadius

            // 计算每个Die的间距（考虑放大倍数）
            double cellWidth = (2 * _displayRadius) / Columns;
            double cellHeight = (2 * _displayRadius) / Rows;

            // Die中心点 = 起始位置 + (列号 + 0.5) * 单元格宽度
            double x = startX + (col + 0.5) * cellWidth;
            double y = startY + (row + 0.5) * cellHeight;

            return new Point(x, y);
        }

        private bool IsPointInWafer(Point point)
        {
            double dx = point.X - _center.X;
            double dy = point.Y - _center.Y;
            double distance = Math.Sqrt(dx * dx + dy * dy);
            // 判断是否在实际晶圆内部（使用实际直径，考虑放大倍数）
            return distance <= _radius;
        }

        // 只绘制有数据的箭头
        private void DrawAllDataArrows()
        {
            foreach (var kvp in _dieData)
            {
                var row = kvp.Key.Item1;
                var col = kvp.Key.Item2;
                var center = GetDieCenter(row, col);
                if (IsPointInWafer(center))
                {
                    DrawSingleArrow(row, col, center, kvp.Value);
                }
            }
        }

        // 绘制单个箭头
        private void DrawSingleArrow(int row, int col, Point center, DieShiftUnitResultInfo data)
        {
            RemoveArrow(row, col);
            var arrow = CreateArrowElement(center, row, col, data);

            if (arrow != null)
            {
                MainCanvas.Children.Add(arrow);
                _arrowElements[(row, col)] = arrow;
            }
        }

        private void RemoveArrow(int row, int col)
        {
            if (_arrowElements.TryGetValue((row, col), out var element))
            {
                MainCanvas.Children.Remove(element);
                _arrowElements.Remove((row, col));
            }
        }

        private Canvas CreateArrowElement(Point center, int row, int col, DieShiftUnitResultInfo data)
        {
            var canvas = new Canvas();
            bool hasData = data != null;

            double xOffset = hasData ? data.XOffset : 0;
            double yOffset = hasData ? data.YOffset : 0;
            double dieShift = Math.Sqrt(xOffset * xOffset + yOffset * yOffset); // 偏移长度

            // 计算偏移比例（偏移长度 / Die对角线长度）
            double ratio = _dieDiagonalLength > 0 ? dieShift / _dieDiagonalLength : 0;

            if (dieShift < 0.001)
            {
                // 零偏移 - 绘制小圆点
                var dot = new Ellipse
                {
                    Width = 4,
                    Height = 4,
                    Fill = hasData ? GrayBrush : LightBlueBrush,
                    Stroke = Brushes.Transparent
                };
                Canvas.SetLeft(dot, center.X - 2);
                Canvas.SetTop(dot, center.Y - 2);
                canvas.Children.Add(dot);
            }
            else
            {
                // 计算箭头方向和长度（考虑放大倍数）
                double magnitude = dieShift * ArrowScale * ZoomFactor;
                magnitude = Math.Max(MinArrowLength, Math.Min(MaxArrowLength, magnitude));

                // 根据坐标轴方向调整箭头方向
                double directionX = xOffset / dieShift;  // X方向单位向量
                double directionY = yOffset / dieShift;  // Y方向单位向量
                
                // 根据坐标轴方向调整Y方向
                if (YAxisUpPositive)
                {
                    directionY = -directionY; // 向上为正，屏幕Y向下，所以取反
                }
                // 如果X轴向左为正，需要取反X方向
                if (!XAxisRightPositive)
                {
                    directionX = -directionX;
                }

                // 计算箭头终点
                double endX = center.X + directionX * magnitude;
                double endY = center.Y + directionY * magnitude;

                // 根据比例选择颜色
                Brush arrowBrush = GetArrowColorByRatio(ratio, hasData);

                // 绘制"→"样式箭头，传递ratio参数
                DrawArrowSymbol(canvas, center, endX, endY, arrowBrush, hasData, ratio);
            }

            // 设置Tooltip（添加比例信息）
            canvas.ToolTip = CreateTooltip(row, col, xOffset, yOffset, dieShift, ratio, hasData);

            return canvas;
        }

        /// <summary>
        /// 根据比例获取箭头颜色
        /// </summary>
        private Brush GetArrowColorByRatio(double ratio, bool hasData)
        {
            if (!hasData) return LightBlueBrush;

            // 根据比例范围返回不同颜色
            if (ratio < 0.6)              // <60%
                return GreenBrush;
            else if (ratio < 0.8)         // [60%, 80%)
                return BlueBrush;
            else if (ratio < 1.0)         // [80%, 100%)
                return PurpleBrush;
            else                          // >100%
                return RedBrush;
        }

        /// <summary>
        /// 使用Path绘制"→"箭头
        /// </summary>
        private void DrawArrowSymbol(Canvas canvas, Point start, double endX, double endY, Brush brush, bool hasData, double ratio = 0)
        {
            double dx = endX - start.X;
            double dy = endY - start.Y;
            double length = Math.Sqrt(dx * dx + dy * dy);

            if (length < 3) return;

            double ux = dx / length;
            double uy = dy / length;

            // 箭头参数
            double headLength = 5.0;
            double headWidth = 3.0;

            // 计算箭头头部点
            Point tip = new Point(endX, endY);

            // 计算箭头头部的两个角点
            double backX = endX - ux * headLength;
            double backY = endY - uy * headLength;

            Point left = new Point(
                backX + headWidth * uy,
                backY - headWidth * ux);

            Point right = new Point(
                backX - headWidth * uy,
                backY + headWidth * ux);

            // 创建Path
            PathFigure figure = new PathFigure
            {
                StartPoint = start,
                IsClosed = false,
                IsFilled = false
            };

            // 添加主线段
            figure.Segments.Add(new LineSegment(tip, true));

            // 添加箭头头部
            figure.Segments.Add(new LineSegment(left, true));
            figure.Segments.Add(new LineSegment(tip, true));
            figure.Segments.Add(new LineSegment(right, true));

            PathGeometry geometry = new PathGeometry();
            geometry.Figures.Add(figure);

            Path path = new Path
            {
                Data = geometry,
                Stroke = brush,
                StrokeThickness = hasData ? GetLineThicknessByRatio(ratio) : 1.0,
                StrokeLineJoin = PenLineJoin.Round
            };

            canvas.Children.Add(path);
        }

        /// <summary>
        /// 根据比例获取线宽
        /// </summary>
        private double GetLineThicknessByRatio(double ratio)
        {
            if (ratio < 0.6) return 1.0;
            else if (ratio < 0.8) return 1.2;
            else if (ratio < 1.0) return 1.5;
            else return 2.0;
        }

        private ToolTip CreateTooltip(int row, int col, double xOffset, double yOffset,
                                     double dieShift, double ratio, bool hasData)
        {
            string tooltipText;

            if (hasData)
            {
                // 获取颜色范围描述
                string colorRange = GetColorRangeDescription(ratio);

                tooltipText = $"Row: {row}\n" +
                             $"Col: {col}\n" +
                             $"OffsetX: {xOffset:+0.000;-0.000}\n" +
                             $"OffsetY: {yOffset:+0.000;-0.000}\n" +
                             $"DieShift: {dieShift:0.000}";
            }
            else
            {
                tooltipText = $"Row: {row}\n" +
                             $"Col: {col}\n" +
                             $"Offset Stage_X: 0.000\n" +
                             $"OffsetY: 0.000\n" +
                             $"DieShift: 0.000";
            }

            return new ToolTip
            {
                Content = tooltipText,
                Background = Brushes.White,
                BorderBrush = Brushes.Black,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(5),
                FontSize = 11
            };
        }

        /// <summary>
        /// 获取颜色范围描述
        /// </summary>
        private string GetColorRangeDescription(double ratio)
        {
            if (ratio < 0.6)
                return "绿色 (<60%)";
            else if (ratio < 0.8)
                return "蓝色 ([60%, 80%))";
            else if (ratio < 1.0)
                return "紫色 ([80%, 100%))";
            else
                return "红色 (>100%)";
        }

        #endregion

        #region Public API - 核心修改：添加数据时立即绘制箭头

        /// <summary>
        /// 添加或更新Die数据，并立即绘制箭头
        /// </summary>
        public void AddOrUpdateDieData(DieShiftUnitResultInfo die)
        {
            if (die == null) return;

            // 存储数据
            _dieData[(die.Row, die.Column)] = die;

            // 立即绘制箭头
            if (_isInitialized)
            {
                var center = GetDieCenter(die.Row, die.Column);
                if (IsPointInWafer(center))
                {
                    DrawSingleArrow(die.Row, die.Column, center, die);
                }
            }
        }

        /// <summary>
        /// 批量添加或更新Die数据，逐个绘制箭头
        /// </summary>
        public void AddOrUpdateDieDataRange(IEnumerable<DieShiftUnitResultInfo> dies)
        {
            if (dies == null) return;

            foreach (var die in dies)
            {
                AddOrUpdateDieData(die);
            }
        }

        /// <summary>
        /// 移除指定位置的Die数据
        /// </summary>
        public void RemoveDieData(int row, int col)
        {
            _dieData.Remove((row, col));

            if (_isInitialized)
            {
                var center = GetDieCenter(row, col);
                if (IsPointInWafer(center))
                {
                    // 移除箭头
                    RemoveArrow(row, col);
                }
            }
        }

        /// <summary>
        /// 清除所有Die数据和箭头
        /// </summary>
        public void ClearAllData()
        {
            _dieData.Clear();

            // 清除所有箭头
            if (_isInitialized)
            {
                foreach (var element in _arrowElements.Values)
                {
                    MainCanvas.Children.Remove(element);
                }
                _arrowElements.Clear();
            }
        }

        public DieShiftUnitResultInfo GetDieData(int row, int col)
        {
            return _dieData.ContainsKey((row, col)) ? _dieData[(row, col)] : null;
        }

        #endregion

        #region Test Data Generation - 修改为逐个添加

        public void GenerateTestData()
        {
            ClearAllData();

            Random random = new Random();

            double centerRow = Rows / 2.0;
            double centerCol = Columns / 2.0;

            // 使用Die对角线作为基准
            double dieDiagonal = _dieDiagonalLength;
            if (dieDiagonal <= 0) dieDiagonal = Math.Sqrt(100 + 100); // 默认10x10

            // 逐个添加数据，会逐个绘制箭头
            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < Columns; col++)
                {
                    var center = GetDieCenter(row, col);
                    if (!IsPointInWafer(center))
                        continue;

                    double offsetLength = random.NextDouble() * dieDiagonal * 1.2;

                    // 随机方向
                    double angle = random.NextDouble() * Math.PI * 2;
                    double xOffset = Math.Cos(angle) * offsetLength;
                    double yOffset = Math.Sin(angle) * offsetLength;

                    // 10%的Die为零偏移
                    if (random.NextDouble() < 0.1)
                    {
                        xOffset = 0;
                        yOffset = 0;
                    }

                    // 逐个添加数据，会触发箭头绘制
                    var die = new DieShiftUnitResultInfo(
                        row, col,
                        $"Die({row},{col})",
                        xOffset, yOffset, 0, 0
                    );

                    AddOrUpdateDieData(die);

                }
            }
        }

        public void GenerateDirectionTestData()
        {
            ClearAllData();

            // 使用Die对角线作为基准
            double dieDiagonal = _dieDiagonalLength;
            if (dieDiagonal <= 0) dieDiagonal = Math.Sqrt(100 + 100);

            int midRow = Rows / 2;
            int midCol = Columns / 2;

            // 四个象限的不同方向和比例，逐个添加
            for (int row = 0; row < Rows; row++)
            {
                for (int col = 0; col < Columns; col++)
                {
                    var center = GetDieCenter(row, col);
                    if (!IsPointInWafer(center))
                        continue;

                    double xOffset = 0, yOffset = 0;
                    double ratio = 0;

                    if (row < midRow && col < midCol)
                    {
                        // 第二象限：左上 - 小比例 (<60%)
                        ratio = 0.4;
                        xOffset = -dieDiagonal * ratio;
                        yOffset = dieDiagonal * ratio;
                    }
                    else if (row < midRow && col >= midCol)
                    {
                        // 第一象限：右上 - 中等比例 ([60%, 80%))
                        ratio = 0.7;
                        xOffset = dieDiagonal * ratio;
                        yOffset = dieDiagonal * ratio;
                    }
                    else if (row >= midRow && col < midCol)
                    {
                        // 第三象限：左下 - 大比例 ([80%, 100%))
                        ratio = 0.9;
                        xOffset = -dieDiagonal * ratio;
                        yOffset = -dieDiagonal * ratio;
                    }
                    else if (row >= midRow && col >= midCol)
                    {
                        // 第四象限：右下 - 超大比例 (>100%)
                        ratio = 1.2;
                        xOffset = dieDiagonal * ratio;
                        yOffset = -dieDiagonal * ratio;
                    }

                    // 中心点设置为零偏移
                    if (Math.Abs(row - midRow) < 1 && Math.Abs(col - midCol) < 1)
                    {
                        xOffset = 0;
                        yOffset = 0;
                        ratio = 0;
                    }

                    // 逐个添加数据，会触发箭头绘制
                    var die = new DieShiftUnitResultInfo(
                        row, col,
                        $"({row},{col})",
                        xOffset, yOffset, 0, 0
                    );

                    AddOrUpdateDieData(die);
                }
            }
        }

        #endregion
    }
}