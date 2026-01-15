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
                new PropertyMetadata(600.0, OnWaferParametersChanged));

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

        #endregion

        #region Private Fields

        // 颜色定义 - 根据比例
        private static readonly SolidColorBrush GreenBrush = Brushes.Green;      // <60%
        private static readonly SolidColorBrush BlueBrush = Brushes.Blue;        // [60%,80%)
        private static readonly SolidColorBrush PurpleBrush = Brushes.Purple;    // [80%,100%)
        private static readonly SolidColorBrush RedBrush = Brushes.Red;          // >100%
        private static readonly SolidColorBrush GrayBrush = Brushes.Gray;        // 零偏移
        private static readonly SolidColorBrush LightBlueBrush = new SolidColorBrush(Color.FromArgb(100, 173, 216, 230)); // 无数据

        // 箭头参数
        private const double ArrowScale = 25.0; // 箭头缩放系数
        private const double MinArrowLength = 0;
        private const double MaxArrowLength = 30;

        // 布局参数
        private Point _center;
        private double _radius;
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

        #endregion

        #region Initialization

        private void InitializeControl()
        {
            if (ActualWidth <= 0 || ActualHeight <= 0)
                return;

            CalculateLayout();
            CalculateDieDiagonalLength();
            DrawWaferOutline();
            // 不再自动绘制所有箭头，只绘制有数据的箭头
            DrawAllDataArrows();
            _isInitialized = true;
        }

        private void CalculateLayout()
        {
            double canvasWidth = ActualWidth;
            double canvasHeight = ActualHeight;

            double margin = 40;
            double availableWidth = canvasWidth - 2 * margin;
            double availableHeight = canvasHeight - 2 * margin;

            // 使用可用区域的最小值作为绘制尺寸
            double drawSize = Math.Min(availableWidth, availableHeight);

            _radius = Math.Min(drawSize / 2, WaferDiameter / 2);
            // 中心点应该是Canvas的中心，不是size/2
            _center = new Point(canvasWidth / 2, canvasHeight / 2);

            _spacingX = (2 * _radius) / Columns;
            _spacingY = (2 * _radius) / Rows;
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
            // 重新绘制所有已添加的数据箭头
            DrawAllDataArrows();
        }

        #endregion

        #region Drawing Methods

        private void DrawWaferOutline()
        {
            var circle = new Ellipse
            {
                Width = _radius * 2,
                Height = _radius * 2,
                Stroke = Brushes.LightGray,
                StrokeThickness = 1.5,
                Fill = Brushes.Transparent
            };

            Canvas.SetLeft(circle, _center.X - _radius);
            Canvas.SetTop(circle, _center.Y - _radius);
            MainCanvas.Children.Add(circle);
        }

        private Point GetDieCenter(int row, int col)
        {
            double startX = _center.X - _radius;
            double startY = _center.Y - _radius;

            // 计算每个Die的间距
            double cellWidth = (2 * _radius) / Columns;
            double cellHeight = (2 * _radius) / Rows;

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
                // 计算箭头方向和长度
                double magnitude = dieShift * ArrowScale;
                magnitude = Math.Max(MinArrowLength, Math.Min(MaxArrowLength, magnitude));

                // 数学坐标系：Y正方向向上，屏幕坐标系：Y正方向向下，所以Y取反
                double directionX = xOffset / dieShift;  // X方向单位向量
                double directionY = -yOffset / dieShift; // Y方向单位向量（取反）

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
                             $"Offset X: 0.000\n" +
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