using JZNB.AOI.Controls.Views.Recipe;
using JZNB.AOI.Model.Map;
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
        #region 依赖属性

        public static readonly DependencyProperty DiePositionsProperty =
            DependencyProperty.Register("DiePositions", typeof(List<DiePosition>),
                typeof(DieShiftMapUC),
                new PropertyMetadata(null, OnDiePositionsChanged));

        public static readonly DependencyProperty WaferDiameterProperty =
            DependencyProperty.Register("WaferDiameter", typeof(double),
                typeof(DieShiftMapUC),
                new PropertyMetadata(300.0, OnWaferPropertyChanged));

        public static readonly DependencyProperty DieWidthProperty =
            DependencyProperty.Register("DieWidth", typeof(double),
                typeof(DieShiftMapUC),
                new PropertyMetadata(10.0, OnWaferPropertyChanged));

        public static readonly DependencyProperty DieHeightProperty =
            DependencyProperty.Register("DieHeight", typeof(double),
                typeof(DieShiftMapUC),
                new PropertyMetadata(10.0, OnWaferPropertyChanged));

        public static readonly DependencyProperty ShowDeviationsProperty =
            DependencyProperty.Register("ShowDeviations", typeof(bool),
                typeof(DieShiftMapUC),
                new PropertyMetadata(true, OnDisplayPropertyChanged));

        public static readonly DependencyProperty ShowAxesProperty =
            DependencyProperty.Register("ShowAxes", typeof(bool),
                typeof(DieShiftMapUC),
                new PropertyMetadata(true, OnDisplayPropertyChanged));

        public static readonly DependencyProperty ShowOriginLinesProperty =
            DependencyProperty.Register("ShowOriginLines", typeof(bool),
                typeof(DieShiftMapUC),
                new PropertyMetadata(true, OnDisplayPropertyChanged));

        public static readonly DependencyProperty ShowGridProperty =
            DependencyProperty.Register("ShowGrid", typeof(bool),
                typeof(DieShiftMapUC),
                new PropertyMetadata(true, OnDisplayPropertyChanged));

        public static readonly DependencyProperty XAxisIntervalProperty =
            DependencyProperty.Register("XAxisInterval", typeof(double),
                typeof(DieShiftMapUC),
                new PropertyMetadata(25.0, OnAxisPropertyChanged));

        public static readonly DependencyProperty YAxisIntervalProperty =
            DependencyProperty.Register("YAxisInterval", typeof(double),
                typeof(DieShiftMapUC),
                new PropertyMetadata(25.0, OnAxisPropertyChanged));

        public static readonly DependencyProperty AxisLabelFormatProperty =
            DependencyProperty.Register("AxisLabelFormat", typeof(string),
                typeof(DieShiftMapUC),
                new PropertyMetadata("F0", OnDisplayPropertyChanged));

        public static readonly DependencyProperty ShowAxisArrowsProperty =
            DependencyProperty.Register("ShowAxisArrows", typeof(bool),
                typeof(DieShiftMapUC),
                new PropertyMetadata(true, OnDisplayPropertyChanged));

        #endregion

        #region 属性

        public List<DiePosition> DiePositions
        {
            get => (List<DiePosition>)GetValue(DiePositionsProperty);
            set => SetValue(DiePositionsProperty, value);
        }

        public double WaferDiameter
        {
            get => (double)GetValue(WaferDiameterProperty);
            set => SetValue(WaferDiameterProperty, value);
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

        public bool ShowDeviations
        {
            get => (bool)GetValue(ShowDeviationsProperty);
            set => SetValue(ShowDeviationsProperty, value);
        }

        public bool ShowAxes
        {
            get => (bool)GetValue(ShowAxesProperty);
            set => SetValue(ShowAxesProperty, value);
        }

        public bool ShowOriginLines
        {
            get => (bool)GetValue(ShowOriginLinesProperty);
            set => SetValue(ShowOriginLinesProperty, value);
        }

        public bool ShowGrid
        {
            get => (bool)GetValue(ShowGridProperty);
            set => SetValue(ShowGridProperty, value);
        }

        public double XAxisInterval
        {
            get => (double)GetValue(XAxisIntervalProperty);
            set => SetValue(XAxisIntervalProperty, value);
        }

        public double YAxisInterval
        {
            get => (double)GetValue(YAxisIntervalProperty);
            set => SetValue(YAxisIntervalProperty, value);
        }

        public string AxisLabelFormat
        {
            get => (string)GetValue(AxisLabelFormatProperty);
            set => SetValue(AxisLabelFormatProperty, value);
        }

        public bool ShowAxisArrows
        {
            get => (bool)GetValue(ShowAxisArrowsProperty);
            set => SetValue(ShowAxisArrowsProperty, value);
        }

        #endregion

        #region 私有字段

        private double _canvasWidth;
        private double _canvasHeight;
        private double _scale;
        private Point _center;
        private bool _isInitialized = false;
        private double _displayWaferDiameter;
        private double _displayAxisLength;


        #endregion

        public DieShiftMapUC()
        {
            InitializeComponent();         
            Loaded += OnLoaded;
            DiePositions = GenerateTestData();
        }

        private List<DiePosition> GenerateTestData()
        {
            var positions = new List<DiePosition>();
            var random = new Random(123);

            // Die对角线长度
            double dieDiagonal = Math.Sqrt(DieWidth * DieWidth + DieHeight * DieHeight);


            // 生成测试点（以晶圆中心为原点）
            for (int i = -15; i <= 15; i+=2)
            {
                for (int j = -15; j <= 15; j+=2)
                {
                    double idealX = i * DieWidth;
                    double idealY = j * DieHeight;

                    // 检查是否在晶圆内
                    if (Math.Sqrt(idealX * idealX + idealY * idealY) <= WaferDiameter)
                    {
                        // 生成随机偏差
                        double deviation = random.NextDouble() * 15; // 0-15mm
                        double angle = random.NextDouble() * Math.PI * 2;

                        double actualX = idealX + Math.Cos(angle) * deviation;
                        double actualY = idealY + Math.Sin(angle) * deviation;

                        positions.Add(new DiePosition(
                            i + 15, // 转换为正索引
                            j + 15,
                            idealX,
                            idealY,
                            actualX,
                            actualY
                        ));
                    }
                }
            }

            return positions;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                _isInitialized = true;
                UpdateDisplay();
            }), System.Windows.Threading.DispatcherPriority.Loaded);
        }

        private void OnCanvasSizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (e.NewSize.Width > 0 && e.NewSize.Height > 0)
            {
                _canvasWidth = e.NewSize.Width;
                _canvasHeight = e.NewSize.Height;
                if (_canvasWidth > 50 && _canvasHeight > 50 && _isInitialized)
                {
                    UpdateDisplay();
                }
            }
        }

        private static void OnDiePositionsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as DieShiftMapUC;
            control?.SafeUpdateDisplay();
        }

        private static void OnWaferPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as DieShiftMapUC;
            control?.SafeUpdateDisplay();
        }

        private static void OnDisplayPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as DieShiftMapUC;
            control?.SafeUpdateDisplay();
        }

        private static void OnAxisPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as DieShiftMapUC;
            control?.SafeUpdateDisplay();
        }

        private void SafeUpdateDisplay()
        {
            if (_isInitialized && _canvasWidth > 50 && _canvasHeight > 50)
            {
                UpdateDisplay();
            }
        }

        private void UpdateDisplay()
        {
            if (_canvasWidth <= 50 || _canvasHeight <= 50)
            {
                _canvasWidth = MainCanvas.ActualWidth;
                _canvasHeight = MainCanvas.ActualHeight;
                if (_canvasWidth <= 50 || _canvasHeight <= 50) return;
            }

            if (DiePositions == null || DiePositions.Count == 0)
                return;

            ClearCanvas();
            SetupWaferCircle();
            DrawGrid();
            DrawAxes();
            DrawDeviations();
        }

        private void ClearCanvas()
        {
            GridCanvas.Children.Clear();
            DeviationCanvas.Children.Clear();
            // 只清除MainCanvas上的坐标轴元素
            RemoveAxesFromMainCanvas();
        }

        private void RemoveAxesFromMainCanvas()
        {
            // 移除MainCanvas上的坐标轴相关元素
            var elementsToRemove = new List<UIElement>();

            foreach (UIElement element in MainCanvas.Children)
            {
                if (element is Line || element is TextBlock || element is Polygon)
                {
                    elementsToRemove.Add(element);
                }
            }

            foreach (var element in elementsToRemove)
            {
                MainCanvas.Children.Remove(element);
            }
        }

  

        private void SetupWaferCircle()
        {
            if (_canvasWidth <= 50 || _canvasHeight <= 50 || WaferDiameter <= 0) return;

            // 计算包含25mm边距的显示直径
            _displayWaferDiameter = WaferDiameter + 50; // 直径两边各加25mm

            _displayAxisLength = _displayWaferDiameter + 50;

            double margin = 40; // 画布边距
            double availableWidth = _canvasWidth - margin * 2;
            double availableHeight = _canvasHeight - margin * 2;

            // 使用显示直径来计算缩放比例
            double scaleX = availableWidth / _displayWaferDiameter;
            double scaleY = availableHeight / _displayWaferDiameter;
            _scale = Math.Min(scaleX, scaleY);

            if (_scale <= 0) _scale = 1.0;

            _center = new Point(_canvasWidth / 2, _canvasHeight / 2);

            // 绘制晶圆圆（实际尺寸）
            WaferCircle.Width = _displayWaferDiameter * _scale;//WaferDiameter->displayDiameter
            WaferCircle.Height = _displayWaferDiameter * _scale;
            Canvas.SetLeft(WaferCircle, _center.X - WaferCircle.Width / 2);
            Canvas.SetTop(WaferCircle, _center.Y - WaferCircle.Height / 2);
        }

        private void DrawAxes()
        {
            if (!ShowAxes) return;

            // 使用包含边距的Axis显示半径
            double displayRadius = (_displayAxisLength) / 2; 

            // 绘制坐标轴（以晶圆中心为原点）
            Point origin = TransformToCanvas(0, 0);
            Point xAxisStart = TransformToCanvas(-displayRadius, 0);
            Point xAxisEnd = TransformToCanvas(displayRadius, 0);

            // WPF坐标系中Y轴正方向是向下的，所以翻转Y轴以符合数学习惯
            Point yAxisStart = TransformToCanvas(0, displayRadius);   // WPF底部对应数学负Y
            Point yAxisEnd = TransformToCanvas(0, -displayRadius);    // WPF顶部对应数学正Y

            // X轴 - 超出晶圆区域
            Line xAxisLine = new Line
            {
                X1 = xAxisStart.X,
                Y1 = origin.Y,
                X2 = xAxisEnd.X,
                Y2 = origin.Y,
                Stroke = Brushes.Black,
                StrokeThickness = 1
            };
            MainCanvas.Children.Add(xAxisLine);

            // Y轴 - 超出晶圆区域
            Line yAxisLine = new Line
            {
                X1 = origin.X,
                Y1 = yAxisStart.Y,  // WPF底部（数学负Y）
                X2 = origin.X,
                Y2 = yAxisEnd.Y,    // WPF顶部（数学正Y）
                Stroke = Brushes.Black,
                StrokeThickness = 1
            };
            MainCanvas.Children.Add(yAxisLine);

            // 绘制原点十字线
            if (ShowOriginLines)
            {
                Line xOriginLine = new Line
                {
                    X1 = origin.X,
                    Y1 = 0,
                    X2 = origin.X,
                    Y2 = _canvasHeight,
                    Stroke = Brushes.LightGray,
                    StrokeThickness = 0.5,
                    StrokeDashArray = new DoubleCollection { 2, 2 }
                };
                MainCanvas.Children.Add(xOriginLine);

                Line yOriginLine = new Line
                {
                    X1 = 0,
                    Y1 = origin.Y,
                    X2 = _canvasWidth,
                    Y2 = origin.Y,
                    Stroke = Brushes.LightGray,
                    StrokeThickness = 0.5,
                    StrokeDashArray = new DoubleCollection { 2, 2 }
                };
                MainCanvas.Children.Add(yOriginLine);
            }

            // 绘制刻度线和标签
            DrawTicksAndLabels(_displayWaferDiameter / 2, origin);

            // 绘制坐标轴箭头 - 超出晶圆区域
            if (ShowAxisArrows)
            {
                DrawAxisArrows(xAxisEnd, yAxisEnd);
            }

            // 绘制坐标轴标题 - 超出晶圆区域
            DrawAxisTitles(xAxisEnd, yAxisEnd, displayRadius);
        }

        private void DrawAxisTitles(Point xAxisEnd, Point yAxisEnd, double displayRadius)
        {
            // 绘制X轴标题（超出晶圆区域）
            TextBlock xAxisTitle = new TextBlock
            {
                Text = "X",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = Brushes.DarkBlue
            };
            // X轴标题放在X轴末端更远的位置
            Canvas.SetLeft(xAxisTitle, xAxisEnd.X + 30);
            Canvas.SetTop(xAxisTitle, xAxisEnd.Y);
            MainCanvas.Children.Add(xAxisTitle);

            // 绘制Y轴标题 - 超出晶圆区域
            TextBlock yAxisTitle = new TextBlock
            {
                Text = "Y",
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = Brushes.DarkBlue,
                LayoutTransform = new RotateTransform(-90)
            };

            // 放置在Y轴顶部更远的位置
            double titleLeft = yAxisEnd.X;
            double titleTop = yAxisEnd.Y - 15;   // 在Y轴顶部稍上方

            Canvas.SetLeft(yAxisTitle, titleLeft);
            Canvas.SetTop(yAxisTitle, titleTop);
            MainCanvas.Children.Add(yAxisTitle);
        }

        private void DrawGrid()
        {
            if (!ShowGrid || DiePositions.Count == 0) return;

            // 使用实际晶圆半径绘制网格
            double waferRadius = WaferDiameter / 2;
            double gridSpacingX = DieWidth;
            double gridSpacingY = DieHeight;

            // 从晶圆中心开始向外绘制网格
            // 向右的网格线
            for (double x = gridSpacingX; x <= waferRadius; x += gridSpacingX)
            {
                // 右侧网格线
                DrawGridLineVertical(x, waferRadius);
                // 左侧网格线
                DrawGridLineVertical(-x, waferRadius);
            }

            // 向上的网格线
            for (double y = gridSpacingY; y <= waferRadius; y += gridSpacingY)
            {
                // 上方网格线
                DrawGridLineHorizontal(y, waferRadius);
                // 下方网格线
                DrawGridLineHorizontal(-y, waferRadius);
            }

            // 绘制中心网格线
            DrawGridLineVertical(0, waferRadius);
            DrawGridLineHorizontal(0, waferRadius);
        }

        private void DrawAxisArrows(Point xAxisEnd, Point yAxisEnd)
        {
            // X轴箭头 - 超出晶圆区域
            Polygon xArrow = new Polygon
            {
                Points = new PointCollection
        {
            new Point(xAxisEnd.X, xAxisEnd.Y),           // 箭头顶点（右端）
            new Point(xAxisEnd.X - 15, xAxisEnd.Y - 8),  // 左下
            new Point(xAxisEnd.X - 15, xAxisEnd.Y + 8)   // 左上
        },
                Fill = Brushes.Black,
                Stroke = Brushes.Black,
                StrokeThickness = 1
            };
            MainCanvas.Children.Add(xArrow);

            // Y轴箭头 - yAxisEnd现在是WPF的顶部（数学正Y）
            Polygon yArrow = new Polygon
            {
                Points = new PointCollection
        {
            new Point(yAxisEnd.X, yAxisEnd.Y),           // 箭头顶点（WPF顶部）
            new Point(yAxisEnd.X - 8, yAxisEnd.Y + 15),  // 左下（在WPF中向下）
            new Point(yAxisEnd.X + 8, yAxisEnd.Y + 15)   // 右下（在WPF中向下）
        },
                Fill = Brushes.Black,
                Stroke = Brushes.Black,
                StrokeThickness = 1
            };
            MainCanvas.Children.Add(yArrow);
        }

        private void DrawTicksAndLabels(double waferRadius, Point origin)
        {
            double tickIntervalX = XAxisInterval;
            double tickIntervalY = YAxisInterval;
            if (tickIntervalX <= 0) tickIntervalX = 20.0;
            if (tickIntervalY <= 0) tickIntervalY = 20.0;

            // X轴刻度 - 只绘制到晶圆边缘，但标签会显示在扩展区域内
            for (double x = -waferRadius; x <= waferRadius; x += tickIntervalX)
            {
                if (Math.Abs(x) < 0.001) continue;

                Point tickPoint = TransformToCanvas(x, 0);

                // 刻度线 - 稍微加长以在扩展区域内更明显
                Line tickLine = new Line
                {
                    X1 = tickPoint.X,
                    Y1 = origin.Y - 8,
                    X2 = tickPoint.X,
                    Y2 = origin.Y,
                    Stroke = Brushes.Black,
                    StrokeThickness = 1
                };
                MainCanvas.Children.Add(tickLine);

                // 标签 - 放在扩展区域内
                TextBlock label = new TextBlock
                {
                    Text = x.ToString(AxisLabelFormat),
                    FontSize = 10,
                    Foreground = Brushes.Black,
                    HorizontalAlignment = HorizontalAlignment.Center
                };
                Canvas.SetLeft(label, tickPoint.X - 12);
                Canvas.SetTop(label, origin.Y + 12);
                MainCanvas.Children.Add(label);
            }

            // Y轴刻度
            for (double mathY = -waferRadius; mathY <= waferRadius; mathY += tickIntervalY)
            {
                if (Math.Abs(mathY) < 0.001) continue;

                Point tickPoint = TransformToCanvas(0, mathY);

                // 刻度线 - 稍微加长
                Line tickLine = new Line
                {
                    X1 = origin.X - 8,
                    Y1 = tickPoint.Y,
                    X2 = origin.X,
                    Y2 = tickPoint.Y,
                    Stroke = Brushes.Black,
                    StrokeThickness = 1
                };
                MainCanvas.Children.Add(tickLine);

                // 标签 - 放在扩展区域内
                TextBlock label = new TextBlock
                {
                    Text = mathY.ToString(AxisLabelFormat),
                    FontSize = 10,
                    Foreground = Brushes.Black,
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                Canvas.SetLeft(label, origin.X - 30);
                Canvas.SetTop(label, tickPoint.Y - 10);
                MainCanvas.Children.Add(label);
            }

            // 原点标签
            TextBlock originLabel = new TextBlock
            {
                Text = "0",
                FontSize = 10,
                Foreground = Brushes.Black,
                FontWeight = FontWeights.Bold
            };
            Canvas.SetLeft(originLabel, origin.X + 5);
            Canvas.SetTop(originLabel, origin.Y + 5);
            MainCanvas.Children.Add(originLabel);
        }


        private void DrawGridLineVertical(double x, double waferRadius)
        {
            var topPoint = TransformToCanvas(x, waferRadius);
            var bottomPoint = TransformToCanvas(x, -waferRadius);

            var line = new Line
            {
                X1 = topPoint.X,
                Y1 = topPoint.Y,
                X2 = bottomPoint.X,
                Y2 = bottomPoint.Y,
                Stroke = Brushes.LightGray,
                StrokeThickness = 0.5,
                Opacity = 0.2
            };

            GridCanvas.Children.Add(line);
        }

        private void DrawGridLineHorizontal(double y, double waferRadius)
        {
            var leftPoint = TransformToCanvas(-waferRadius, y);
            var rightPoint = TransformToCanvas(waferRadius, y);

            var line = new Line
            {
                X1 = leftPoint.X,
                Y1 = leftPoint.Y,
                X2 = rightPoint.X,
                Y2 = rightPoint.Y,
                Stroke = Brushes.LightGray,
                StrokeThickness = 0.5,
                Opacity = 0.2
            };

            GridCanvas.Children.Add(line);
        }

        private Point TransformToCanvas(double x, double y)
        {
            // 将物理坐标转换为画布坐标（原点在晶圆中心）
            var canvasX = _center.X + x * _scale;
            var canvasY = _center.Y + y * _scale;
            return new Point(canvasX, canvasY);
        }

        private bool IsPointInWafer(double x, double y)
        {
            var distance = Math.Sqrt(x * x + y * y);
            return distance <= WaferDiameter / 2;
        }

        private void DrawDeviations()
        {
            if (!ShowDeviations || DiePositions.Count == 0) return;

            foreach (var die in DiePositions)
            {
                if (!IsPointInWafer(die.IdealX, die.IdealY) &&
                    !IsPointInWafer(die.ActualX, die.ActualY))
                    continue;

                var idealPoint = TransformToCanvas(die.IdealX, die.IdealY);
                var actualPoint = TransformToCanvas(die.ActualX, die.ActualY);

                DrawSimpleScaledDeviation(idealPoint, actualPoint, die);
            }
        }

        private void DrawSimpleScaledDeviation(Point idealPoint, Point actualPoint, DiePosition die)
        {
            double deviation = die.Deviation;
            double diagonal = Math.Sqrt(DieWidth * DieWidth + DieHeight * DieHeight);
            double ratio = deviation / diagonal;

            double dx = actualPoint.X - idealPoint.X;
            double dy = actualPoint.Y - idealPoint.Y;
            double length = Math.Sqrt(dx * dx + dy * dy);

            double lineWidth = Math.Max(0.8, Math.Min(2.0, deviation * 0.1));
            double arrowSize = Math.Max(4.0, Math.Min(9.0, length * 0.35));
            double arrowWidth = Math.Max(2.0, Math.Min(6.0, length * 0.25));

            Color deviationColor = GetColorByDeviationRatio(ratio);
            Brush deviationBrush = new SolidColorBrush(deviationColor);

            ToolTip sharedToolTip = CreateSharedToolTip(die, ratio);

            if (length > 1)
            {
                double ux = dx / length;
                double uy = dy / length;

                // 主线条终点（箭头开始的地方）
                Point arrowStart = new Point(
                    idealPoint.X + ux * (length - arrowSize * 0.3),
                    idealPoint.Y + uy * (length - arrowSize * 0.3));

                // 1. 绘制主线条（到箭头起点）
                var mainLine = new Line
                {
                    X1 = idealPoint.X,
                    Y1 = idealPoint.Y,
                    X2 = arrowStart.X,
                    Y2 = arrowStart.Y,
                    Stroke = deviationBrush,
                    StrokeThickness = lineWidth,
                    StrokeEndLineCap = PenLineCap.Round,
                    Opacity = 0.9
                };

                mainLine.ToolTip = sharedToolTip;
                DeviationCanvas.Children.Add(mainLine);

                // 2. 使用两条线绘制V型箭头（替换原来的Polygon）
                // 箭头尖在actualPoint
                double arrowTipX = actualPoint.X;
                double arrowTipY = actualPoint.Y;

                // 计算箭头两侧的点（保持原来的计算逻辑）
                double vx = -uy * arrowWidth;
                double vy = ux * arrowWidth;

                double leftX = arrowTipX - ux * arrowSize + vx;
                double leftY = arrowTipY - uy * arrowSize + vy;

                double rightX = arrowTipX - ux * arrowSize - vx;
                double rightY = arrowTipY - uy * arrowSize - vy;

                // 绘制左侧箭头线
                var leftArrowLine = new Line
                {
                    X1 = arrowTipX,
                    Y1 = arrowTipY,
                    X2 = leftX,
                    Y2 = leftY,
                    Stroke = deviationBrush,
                    StrokeThickness = lineWidth * 0.5, // 保持原来的粗细
                    Opacity = 0.9
                };

                // 绘制右侧箭头线
                var rightArrowLine = new Line
                {
                    X1 = arrowTipX,
                    Y1 = arrowTipY,
                    X2 = rightX,
                    Y2 = rightY,
                    Stroke = deviationBrush,
                    StrokeThickness = lineWidth * 0.5, // 保持原来的粗细
                    Opacity = 0.9
                };

                leftArrowLine.ToolTip = sharedToolTip;
                rightArrowLine.ToolTip = sharedToolTip;

                DeviationCanvas.Children.Add(leftArrowLine);
                DeviationCanvas.Children.Add(rightArrowLine);

                // 3. 连接线（从主线条末端到箭头底部中心）
                double arrowBaseCenterX = (leftX + rightX) / 2;
                double arrowBaseCenterY = (leftY + rightY) / 2;

                var connectorLine = new Line
                {
                    X1 = arrowStart.X,
                    Y1 = arrowStart.Y,
                    X2 = arrowBaseCenterX,
                    Y2 = arrowBaseCenterY,
                    Stroke = deviationBrush,
                    StrokeThickness = lineWidth * 0.7,
                    Opacity = 0.8
                };

                connectorLine.ToolTip = sharedToolTip;
                DeviationCanvas.Children.Add(connectorLine);
            }
            else if (length > 0.3)
            {
                // 小偏差：只画线
                var line = new Line
                {
                    X1 = idealPoint.X,
                    Y1 = idealPoint.Y,
                    X2 = actualPoint.X,
                    Y2 = actualPoint.Y,
                    Stroke = deviationBrush,
                    StrokeThickness = lineWidth,
                    StrokeEndLineCap = PenLineCap.Round,
                    Opacity = 0.9
                };

                line.ToolTip = sharedToolTip;
                DeviationCanvas.Children.Add(line);
            }
            else
            {
                // 极小偏差：点
                var dot = new Ellipse
                {
                    Width = 2,
                    Height = 2,
                    Fill = deviationBrush,
                    ToolTip = sharedToolTip
                };

                Canvas.SetLeft(dot, idealPoint.X - 1);
                Canvas.SetTop(dot, idealPoint.Y - 1);
                DeviationCanvas.Children.Add(dot);
            }
        }

        private Color GetColorByDeviationRatio(double ratio)
        {
            if (ratio < 0.6)
                return Colors.Green;      // 绿色
            else if (ratio < 0.8)
                return Colors.Blue;     // 蓝色
            else if (ratio < 1.0)
                return Colors.Purple;     // 紫色
            else
                return Colors.Red;      // 红色
        }


        private ToolTip CreateSharedToolTip(DiePosition die, double ratio)
        {
            var stackPanel = new StackPanel
            {
                Margin = new Thickness(5)
            };

            var titleRow = CreateTooltipRow("Row", die.Row.ToString(), "Column", die.Column.ToString());
            stackPanel.Children.Add(titleRow);

            double offsetX = die.ActualX - die.IdealX;
            double offsetY = die.ActualY - die.IdealY;
            var offsetRow = CreateTooltipRow("Shift X", $"{offsetX:F3} mm", "Shift Y", $"{offsetY:F3} mm");
            stackPanel.Children.Add(offsetRow);

            var idealRow = CreateTooltipRow("Ideal X", $"{die.IdealX:F3} mm", "Ideal Y", $"{die.IdealY:F3} mm");
            stackPanel.Children.Add(idealRow);

            var actualRow = CreateTooltipRow("Actual X", $"{die.ActualX:F3} mm", "Actual Y", $"{die.ActualY:F3} mm");
            stackPanel.Children.Add(actualRow);

            return new ToolTip
            {
                Content = stackPanel,
                Background = Brushes.White,
                BorderBrush = Brushes.LightGray,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(0)
            };
        }

        private StackPanel CreateTooltipRow(string label1, string value1, string label2, string value2)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal };

            var col1 = new StackPanel { Orientation = Orientation.Horizontal };
            col1.Children.Add(new TextBlock
            {
                Text = $"{label1}:",
                Width = 60,
                FontWeight = FontWeights.SemiBold
            });
            col1.Children.Add(new TextBlock
            {
                Text = value1,
                Margin = new Thickness(5, 0, 20, 0)
            });

            var col2 = new StackPanel { Orientation = Orientation.Horizontal };
            col2.Children.Add(new TextBlock
            {
                Text = $"{label2}:",
                Width = 40,
                FontWeight = FontWeights.SemiBold
            });
            col2.Children.Add(new TextBlock
            {
                Text = value2,
                Margin = new Thickness(5, 0, 0, 0)
            });

            row.Children.Add(col1);
            row.Children.Add(col2);

            return row;
        }

        private Brush GetRatioColorBrush(double ratio)
        {
            return new SolidColorBrush(GetColorByDeviationRatio(ratio));
        }
    }
}
