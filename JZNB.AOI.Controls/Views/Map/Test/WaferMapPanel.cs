using JZNB.AOI.Model;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Motion;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using PoInt = System.Windows.Point;

namespace JZNB.AOI.Controls.Views.Map.Test
{
    /// <summary>
    /// 晶圆图渲染控件
    /// 继承自 FrameworkElement：WPF的基础UI元素类
    /// </summary>
    public class WaferMapPanel : FrameworkElement
    {
        #region 私有字段
        /// <summary>
        /// Visual对象的集合
        /// 管理所有要绘制的视觉层
        /// </summary>
        private readonly VisualCollection visuals;

        /// <summary>
        /// 晶圆背景层
        /// </summary>
        private readonly DrawingVisual backgroundVisual;

        /// <summary>
        /// Unit层 - 绘制所有的Unit方块
        /// </summary>
        private readonly DrawingVisual unitVisual;

        /// <summary>
        /// 选择高亮层 - 绘制选中Die的边框
        /// </summary>
        private readonly DrawingVisual selectionVisual;

        /// <summary>
        /// 悬停高亮层 - 绘制鼠标悬停的Die
        /// </summary>
        private readonly DrawingVisual hoverVisual;

        /// <summary>
        /// 框选矩形层 - 绘制框选时的矩形
        /// </summary>
        private readonly DrawingVisual selectionRectVisual;




        /// <summary>
        /// 位置到Unit的映射
        /// </summary>
        private Dictionary<(int row, int col), UnitInfo> unitMap = new();


        /// <summary>
        /// Unit到显示边界的映射
        /// </summary>
        private Dictionary<UnitInfo, Rect> unitBoundsMap = new();


        // 布局参数
        private double unitWidth;
        private double unitHeight;
        private double startX;
        private double startY;
        private double waferRadius;
        private PoInt waferCenter;
        private double waferDiameter;


        // 交互状态
        /// <summary>
        /// 是否正在框选
        /// </summary>
        private bool isSelecting;
        /// <summary>
        /// 框选起始点
        /// </summary>
        private PoInt selectionStart;
        /// <summary>
        /// 框选矩形区域
        /// </summary>
        private Rect selectionRect;

        /// <summary>
        /// 是否正在平移
        /// </summary>
        private bool isPanning;

        /// <summary>
        /// 平移起始点
        /// </summary>
        private PoInt panStart;

        /// <summary>
        /// 平移偏移量
        /// </summary>
        private PoInt panOffset;

        /// <summary>
        /// 变换矩阵
        /// </summary>
        private MatrixTransform transform = new MatrixTransform();

        /// <summary>
        /// 缩放比例
        /// </summary>
        private double scale = 1.0;

        /// <summary>
        /// 偏移量
        /// </summary>
        private PoInt offset = new PoInt(0, 0);
        private UnitInfo currentHoverUnit;

        private IMotionService motionService;
        #endregion

        #region 静态画刷和画笔（冻结以提高性能）
        /// <summary>
        /// 绘制背景
        /// </summary>
        private static readonly Brush WaferBackgroundBrush = new SolidColorBrush(Color.FromRgb(45, 45, 48));

        /// <summary>
        /// 良品颜色
        /// </summary>
        private static readonly Brush GoodBrush = new SolidColorBrush(Color.FromRgb(76, 175, 80));

        /// <summary>
        /// 不良品颜色
        /// </summary>
        private static readonly Brush BadBrush = new SolidColorBrush(Color.FromRgb(244, 67, 54));


        /// <summary>
        /// 待处理颜色
        /// </summary>
        private static readonly Brush PendingBrush = new SolidColorBrush(Color.FromRgb(255, 215, 0));

        /// <summary>
        /// 未激活颜色
        /// </summary>
        private static readonly Brush InactiveBrush = new SolidColorBrush(Color.FromRgb(169, 169, 169));

        /// <summary>
        /// 选中颜色
        /// </summary>
        private static readonly Brush SelectedBrush = new SolidColorBrush(Color.FromRgb(255, 140, 0));

        /// <summary>
        /// 悬停颜色
        /// </summary>
        private static readonly Brush HoverBrush = new SolidColorBrush(Color.FromArgb(80, 255, 255, 255));

        /// <summary>
        /// 框选矩形填充色
        /// </summary>
        private static readonly Brush SelectionRectFill = new SolidColorBrush(Color.FromArgb(40, 33, 150, 243));


        /// <summary>
        /// Wafer画笔 - 深灰色，0.5像素宽
        /// </summary>
        private static readonly Pen WaferBorderPen = new Pen(Brushes.Gray, 2);
        /// <summary>
        /// Die边框画笔 - 深灰色，0.5像素宽
        /// </summary>
        private static readonly Pen UnitBorderPen = new Pen(Brushes.DarkGray, 0.5);

        /// <summary>
        /// 选中边框画笔 - 黄色，0.5像素宽
        /// </summary>
        private static readonly Pen SelectedPen = new Pen(Brushes.Yellow, 0.5);

        /// <summary>
        /// 悬停边框画笔 - 白色，0.5像素宽
        /// </summary>
        private static readonly Pen HoverPen = new Pen(Brushes.White, 0.5);

        /// <summary>
        /// 框选矩形边框画笔
        /// </summary>
        private static readonly Pen SelectionRectPen = new Pen(new SolidColorBrush(Color.FromRgb(33, 150, 243)), 1) { DashStyle = DashStyles.Dash };

        #endregion

        #region 构造函数

        static WaferMapPanel()
        {
            // 冻结所有静态资源
            WaferBackgroundBrush.Freeze();
            GoodBrush.Freeze();
            BadBrush.Freeze();
            PendingBrush.Freeze();
            InactiveBrush.Freeze();
            SelectedBrush.Freeze();
            HoverBrush.Freeze();
            SelectionRectFill.Freeze();
            WaferBorderPen.Freeze();
            UnitBorderPen.Freeze();
            SelectedPen.Freeze();
            HoverPen.Freeze();
            SelectionRectPen.Freeze();
        }

        public WaferMapPanel()
        {
            // 创建Visual集合，传入this作为父元素
            visuals = new VisualCollection(this);

            // 创建各个绘制层
            backgroundVisual = new DrawingVisual(); // 背景层
            unitVisual = new DrawingVisual();               // Unit层
            selectionVisual = new DrawingVisual();      // 选择层
            hoverVisual = new DrawingVisual();           // 悬停层
            selectionRectVisual = new DrawingVisual();  // 框选层

            // 按顺序添加到集合（先添加的在底层）
            visuals.Add(backgroundVisual);
            visuals.Add(unitVisual);
            visuals.Add(selectionVisual);
            visuals.Add(hoverVisual);
            visuals.Add(selectionRectVisual);

            // 绑定鼠标事件
            this.MouseLeftButtonDown += OnMouseLeftButtonDown;  // 左键按下
            this.MouseLeftButtonUp += OnMouseLeftButtonUp;            // 左键释放
            this.MouseMove += OnMouseMove;                                      // 鼠标移动
            this.MouseWheel += OnMouseWheel;                                    // 滚轮滚动
            this.MouseRightButtonDown += OnMouseRightButtonDown;  // 右键按下
            this.MouseRightButtonUp += OnMouseRightButtonUp;           // 右键释放
            this.MouseLeave += OnMouseLeave;                                        // 鼠标离开

            motionService = NavService.Services?.GetService<IMotionService>();

            // 裁剪超出边界的内容
            this.ClipToBounds = true;
        }

        #endregion

        #region 依赖属性
        /// <summary>
        /// 当前Recipe
        /// </summary>
        public MeasureRecipe CurrentRecipe
        {
            get { return (MeasureRecipe)GetValue(CurrentRecipeProperty); }
            set { SetValue(CurrentRecipeProperty, value); }
        }


        public static readonly DependencyProperty CurrentRecipeProperty =
            DependencyProperty.Register(
                nameof(CurrentRecipe),
                typeof(MeasureRecipe),
                typeof(WaferMapPanel),
                new PropertyMetadata(null, OnLayoutPropertyChanged));

        /// <summary>
        /// 选中的Unit列表
        /// </summary>
        public ObservableCollection<UnitInfo> SelectedUnitLists
        {
            get => (ObservableCollection<UnitInfo>)GetValue(SelectedDiesProperty);
            set => SetValue(SelectedDiesProperty, value);
        }

        public static readonly DependencyProperty SelectedDiesProperty =
            DependencyProperty.Register("SelectedUnitLists", typeof(ObservableCollection<UnitInfo>), typeof(WaferMapPanel),
                new PropertyMetadata(new ObservableCollection<UnitInfo>()));




        /// <summary>
        /// 当前选择的Unit -> 单颗情况下
        /// </summary>
        public UnitInfo SelectUnit
        {
            get { return (UnitInfo)GetValue(SelectUnitProperty); }
            set { SetValue(SelectUnitProperty, value); }
        }

        public static readonly DependencyProperty SelectUnitProperty =
            DependencyProperty.Register(
                nameof(SelectUnit),
                typeof(UnitInfo),
                typeof(WaferMapPanel),
                new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));



        /// <summary>
        /// 是否启用多选
        /// </summary>
        public bool EnableMultiSelect
        {
            get { return (bool)GetValue(EnableMultiSelectProperty); }
            set { SetValue(EnableMultiSelectProperty, value); }
        }

        public static readonly DependencyProperty EnableMultiSelectProperty =
            DependencyProperty.Register(nameof(EnableMultiSelect), typeof(bool), typeof(WaferMapPanel), new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));


        /// <summary>
        /// 是否启用选中Unit 后  移动到Unit中心位置上面
        /// </summary>
        public bool EnableMoveSelectUnit
        {
            get { return (bool)GetValue(EnableMoveSelectUnitProperty); }
            set { SetValue(EnableMoveSelectUnitProperty, value); }
        }

        public static readonly DependencyProperty EnableMoveSelectUnitProperty =
            DependencyProperty.Register(nameof(EnableMoveSelectUnit), typeof(bool), typeof(WaferMapPanel), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));



        public int ControlWidth
        {
            get { return (int)GetValue(ControlWidthProperty); }
            set { SetValue(ControlWidthProperty, value); }
        }

        public static readonly DependencyProperty ControlWidthProperty =
            DependencyProperty.Register(nameof(ControlWidth), typeof(int), typeof(WaferMapPanel), new PropertyMetadata(800));


        public int ControlHeight
        {
            get { return (int)GetValue(ControlHeightProperty); }
            set { SetValue(ControlHeightProperty, value); }
        }

        public static readonly DependencyProperty ControlHeightProperty =
            DependencyProperty.Register(nameof(ControlHeight), typeof(int), typeof(WaferMapPanel), new PropertyMetadata(800));



        /// <summary>
        /// 选中Die的个数
        /// </summary>
        public int SelectDieCount
        {
            get { return (int)GetValue(SelectDieCountProperty); }
            set { SetValue(SelectDieCountProperty, value); }
        }

        public static readonly DependencyProperty SelectDieCountProperty =
            DependencyProperty.Register(nameof(SelectDieCount), typeof(int), typeof(WaferMapPanel), new PropertyMetadata(0));


        #endregion

        #region 属性变化回调
        private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var panel = (WaferMapPanel)d;
            panel.BuildUnitMap();
            panel.InvalidateAll();
        }

        #endregion

        #region 重写

        protected override int VisualChildrenCount => visuals.Count;

        protected override Visual GetVisualChild(int index)
        {
            if (index < 0 || index >= visuals.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            return visuals[index];
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            var width = double.IsInfinity(availableSize.Width) ? 800 : availableSize.Width;
            var height = double.IsInfinity(availableSize.Height) ? 800 : availableSize.Height;
            return new Size(width, height);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            // 每次重新布局时重置变换
            ResetTransform();

            CalculateLayout(finalSize);
            InvalidateAll();
            return finalSize;
        }


        /// <summary>
        /// 重置变换（不重置scale和offset，只确保变换正确应用）
        /// </summary>
        private void ResetTransform()
        {
            // 如果需要完全重置
            scale = 1.0;
            offset = new PoInt(0, 0);

            var matrix = Matrix.Identity;
            transform = new MatrixTransform(matrix);

            backgroundVisual.Transform = transform;
            unitVisual.Transform = transform;
            selectionVisual.Transform = transform;
            hoverVisual.Transform = transform;
        }
        #endregion


        #region 布局计算

        /// <summary>
        /// 计算布局参数
        /// </summary>
        private void CalculateLayout(Size size)
        {
            // 取宽高的最小值作为晶圆直径
            waferDiameter = Math.Min(size.Width, size.Height);
            waferRadius = waferDiameter / 2;
            waferCenter = new PoInt(size.Width / 2, size.Height / 2);

            if (CurrentRecipe?.WaferMapInfo == null) return;

            var waferInfo = CurrentRecipe.WaferMapInfo;
            int rowCount = waferInfo.MapRow;
            int colCount = waferInfo.MapColumn;

            if (rowCount <= 0 || colCount <= 0) return;

            // 计算每个Unit的大小（基于直径均匀分布）
            unitWidth = waferDiameter / colCount;
            unitHeight = waferDiameter / rowCount;

            // 计算起始位置（让Unit网格居中于晶圆）
            startX = waferCenter.X - (waferDiameter / 2);
            startY = waferCenter.Y - (waferDiameter / 2);
        }

        /// <summary>
        /// 构建Unit映射字典
        /// </summary>
        private void BuildUnitMap()
        {
            unitMap.Clear();
            unitBoundsMap.Clear();
            SelectedUnitLists.Clear();

            if (CurrentRecipe?.WaferMapInfo?.UnitInfos == null) return;

            foreach (var listunit in CurrentRecipe.WaferMapInfo.UnitInfos)
            {
                foreach (var unit in listunit)
                {
                    if (unit == null) continue;
                    unitMap[(unit.Row, unit.Column)] = unit;
                }
            }
        }

        /// <summary>
        /// 计算Unit的显示边界
        /// </summary>
        private Rect GetUnitBounds(int row, int col)
        {
            double x = (startX - (unitWidth / 2)) + col * unitWidth;
            double y = (startY + (unitHeight / 2)) + row * unitHeight;
            return new Rect(x, y, unitWidth, unitHeight);
        }

        /// <summary>
        /// 检查矩形是否在晶圆圆形边界内
        /// </summary>
        private bool IsRectInWafer(Rect bounds)
        {
            // 获取矩形中心点
            var center = new PoInt(
                bounds.X + bounds.Width / 2,
                bounds.Y + bounds.Height / 2);

            // 计算到晶圆中心的距离
            double distance = Math.Sqrt(
                Math.Pow(center.X - waferCenter.X, 2) +
                Math.Pow(center.Y - waferCenter.Y, 2));

            // 在晶圆半径内
            return distance < waferRadius - Math.Min(unitWidth / 2, unitHeight / 2);
        }

        #endregion

        #region 渲染方法

        /// <summary>
        /// 重绘所有内容
        /// </summary>
        public void InvalidateAll()
        {
            DrawBackground();
            DrawUnits();
            DrawSelection();
        }

        /// <summary>
        /// 绘制晶圆背景（圆形 + Notch缺口）
        /// </summary>
        private void DrawBackground()
        {
            using var dc = backgroundVisual.RenderOpen();

            if (waferRadius <= 0) return;

            // 创建带Notch的晶圆几何图形
            var waferGeometry = CreateWaferGeometryWithNotch();

            // 绘制晶圆背景
            dc.DrawGeometry(WaferBackgroundBrush, WaferBorderPen, waferGeometry);
        }

        /// <summary>
        /// 创建带Notch缺口的晶圆几何图形
        /// </summary>
        private Geometry CreateWaferGeometryWithNotch()
        {
            // 1. 创建圆形
            var ellipse = new EllipseGeometry(waferCenter, waferRadius, waferRadius);

            // 2. 创建Notch三角形（底部中心位置）
            double notchWidth = waferRadius * 0.015;  // Notch宽度
            double notchHeight = waferRadius * 0.015; // Notch高度

            var notchGeometry = new PathGeometry();
            var notchFigure = new PathFigure
            {
                StartPoint = new PoInt(waferCenter.X - notchWidth, waferCenter.Y + waferRadius),
                IsClosed = true
            };

            // 三角形的三个点
            notchFigure.Segments.Add(new LineSegment(
                new PoInt(waferCenter.X, waferCenter.Y + waferRadius - notchHeight), true));
            notchFigure.Segments.Add(new LineSegment(
                new PoInt(waferCenter.X + notchWidth, waferCenter.Y + waferRadius), true));

            notchGeometry.Figures.Add(notchFigure);

            // 3. 从圆形中减去三角形
            return new CombinedGeometry(GeometryCombineMode.Exclude, ellipse, notchGeometry);
        }

        /// <summary>
        /// 绘制所有Unit
        /// </summary>
        private void DrawUnits()
        {
            using var dc = unitVisual.RenderOpen();

            if (CurrentRecipe?.WaferMapInfo == null) return;

            var waferInfo = CurrentRecipe.WaferMapInfo;
            int rowCount = waferInfo.MapRow;
            int colCount = waferInfo.MapColumn;

            if (rowCount <= 0 || colCount <= 0) return;

            unitBoundsMap.Clear();

            // 遍历所有行列位置
            for (int row = 0; row < rowCount; row++)
            {
                for (int col = 0; col < colCount; col++)
                {
                    var bounds = GetUnitBounds(row, col);

                    // 检查是否在晶圆圆形边界内
                    if (!IsRectInWafer(bounds)) continue;

                    // 查找该位置的Unit
                    UnitInfo unit = null;
                    unitMap.TryGetValue((row, col), out unit);

                    // 保存边界映射
                    if (unit != null)
                    {
                        unitBoundsMap[unit] = bounds;
                    }

                    // 获取颜色并绘制
                    var brush = GetUnitBrush(unit);
                    dc.DrawRectangle(brush, UnitBorderPen, bounds);

                    // 如果Unit足够大且存在，绘制坐标文本
                    if (bounds.Width > 20 && bounds.Height > 15)
                    {
                        DrawUnitText(dc, row, col, bounds);
                    }
                }
            }
        }

        /// <summary>
        /// 绘制Unit上的坐标文本
        /// </summary>
        private void DrawUnitText(DrawingContext dc, int row, int col, Rect bounds)
        {
            string text = $"{row},{col}";
            double fontSize = Math.Min(bounds.Width, bounds.Height) * 0.25;
            fontSize = Math.Max(fontSize, 6); // 最小字体6

            var formattedText = new FormattedText(
                text,
                System.Globalization.CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface("Segoe UI"),
                fontSize,
                Brushes.White,
                VisualTreeHelper.GetDpi(this).PixelsPerDip);

            formattedText.MaxTextWidth = bounds.Width - 2;
            formattedText.MaxTextHeight = bounds.Height - 2;
            formattedText.TextAlignment = TextAlignment.Center;

            var textX = bounds.X + (bounds.Width - formattedText.Width) / 2;
            var textY = bounds.Y + (bounds.Height - formattedText.Height) / 2;

            dc.DrawText(formattedText, new PoInt(textX, textY));
        }

        /// <summary>
        /// 根据Unit状态获取对应的画刷颜色
        /// </summary>
        private Brush GetUnitBrush(UnitInfo unit)
        {
            // 没有Unit数据时显示未激活颜色
            if (unit == null)
                return InactiveBrush;

            // 选中状态
            if (unit.IsActive && SelectedUnitLists.Contains(unit))
            {
                return SelectedBrush;
            }

            // 未激活
            if (!unit.IsActive)
                return InactiveBrush;

            return PendingBrush;
        }

        /// <summary>
        /// 绘制选中边框
        /// </summary>
        private void DrawSelection()
        {
            using var dc = selectionVisual.RenderOpen();

            foreach (var unit in SelectedUnitLists)
            {
                if (unitBoundsMap.TryGetValue(unit, out var bounds) && unit.IsActive)
                {
                    dc.DrawRectangle(null, SelectedPen, bounds);
                }
            }
        }

        /// <summary>
        /// 绘制悬停高亮
        /// </summary>
        private void DrawHover(UnitInfo unit)
        {
            using var dc = hoverVisual.RenderOpen();

            if (unit != null && unitBoundsMap.TryGetValue(unit, out var bounds))
            {
                dc.DrawRectangle(HoverBrush, HoverPen, bounds);
            }
        }

        /// <summary>
        /// 绘制框选矩形
        /// </summary>
        private void DrawSelectionRect()
        {
            using var dc = selectionRectVisual.RenderOpen();

            if (isSelecting && selectionRect.Width > 0 && selectionRect.Height > 0)
            {
                dc.DrawRectangle(SelectionRectFill, SelectionRectPen, selectionRect);
            }
        }

        #endregion


        #region 鼠标事件处理

        private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // 开始框选
            isSelecting = true;
            var position = e.GetPosition(this);
            selectionStart = position;
            selectionRect = new Rect(position, new Size(0, 0));
            // 非Ctrl点击时清除之前的选择
            if (!Keyboard.IsKeyDown(Key.LeftCtrl) && !Keyboard.IsKeyDown(Key.RightCtrl))
            {
                ClearSelection();
            }

            CaptureMouse();
            e.Handled = true;
        }

        private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!isSelecting) return;

            isSelecting = false;
            //释放鼠标捕获
            ReleaseMouseCapture();

            //获取鼠标松开时的位置坐标（相对于当前控件的位置）
            var position = e.GetPosition(this);

            // 框选区域很小时视为点击选择
            if ((selectionRect.Width < unitWidth && selectionRect.Height < unitHeight) && !EnableMultiSelect)
            {
                var unit = GetUnitAtPosition(position);
                if (unit != null)
                {
                    //如果是按下Ctrl 键
                    if (Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl))
                    {
                        // 检查元素是否存在。
                        if (SelectedUnitLists.Contains(unit))
                            //存在移除
                            SelectedUnitLists.Remove(unit);
                        else
                            //不存在添加
                            SelectedUnitLists.Add(unit);
                    }
                    else
                    {
                        ClearSelection();
                        SelectedUnitLists.Add(unit);
                    }
                }
            }
            else if (EnableMultiSelect)
            {
                // 框选多个Unit
                SelectUnitsInRect(selectionRect);
            }


            // 同步更新 SelectedUnit（取第一个选中的元素）
            SelectUnit = SelectedUnitLists.FirstOrDefault();
            // 清除框选矩形并重绘
            selectionRect = Rect.Empty;
            if (EnableMoveSelectUnit)
            {

            }

            DrawSelectionRect();
            DrawUnits();
            DrawSelection();

            e.Handled = true;
        }

        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            var position = e.GetPosition(this);

            if (isSelecting)
            {
                // 更新框选矩形
                selectionRect = new Rect(
                    Math.Min(selectionStart.X, position.X),
                    Math.Min(selectionStart.Y, position.Y),
                    Math.Abs(position.X - selectionStart.X),
                    Math.Abs(position.Y - selectionStart.Y));

                DrawSelectionRect();
            }
            else if (isPanning)
            {
                // 平移
                var delta = position - panStart;
                offset = new PoInt(panOffset.X + delta.X, panOffset.Y + delta.Y);
                UpdateTransform();
            }
            else
            {
                // 悬停高亮
                var unit = GetUnitAtPosition(position);
                if (unit != currentHoverUnit)
                {
                    currentHoverUnit = unit;
                    DrawHover(unit);
                }
            }
        }

        private void OnMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var position = e.GetPosition(this);
            var delta = e.Delta > 0 ? 1.1 : 0.9;

            var newScale = scale * delta;
            if (newScale < 0.1 || newScale > 10) return;

            // 以鼠标位置为中心缩放
            offset = new PoInt(
                position.X - (position.X - offset.X) * delta,
                position.Y - (position.Y - offset.Y) * delta);

            scale = newScale;
            UpdateTransform();

            e.Handled = true;
        }

        private void OnMouseRightButtonDown(object sender, MouseButtonEventArgs e)
        {
            isPanning = true;
            panStart = e.GetPosition(this);
            panOffset = offset;
            CaptureMouse();
            e.Handled = true;
        }

        private void OnMouseRightButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (isPanning)
            {
                isPanning = false;
                ReleaseMouseCapture();

                // 双击右键重置视图
                if (e.ClickCount == 2)
                {
                    ResetView();
                }
            }
            e.Handled = true;
        }

        private void OnMouseLeave(object sender, MouseEventArgs e)
        {
            currentHoverUnit = null;
            DrawHover(null);
            ToolTip = null;
        }

        #endregion

        #region 选择处理方法

        /// <summary>
        /// 根据屏幕位置获取Unit
        /// </summary>
        private UnitInfo GetUnitAtPosition(PoInt position)
        {
            // 逆变换到逻辑坐标
            var logicalPos = transform.Inverse?.Transform(position) ?? position;

            foreach (var kvp in unitBoundsMap)
            {
                if (kvp.Value.Contains(logicalPos) && kvp.Key.IsActive == true)
                {
                    return kvp.Key;
                }
            }
            return null;
        }

        /// <summary>
        /// 选择矩形框内的所有Unit
        /// </summary>
        /// <param name="rect">框选的矩形区域（屏幕坐标）</param>
        private void SelectUnitsInRect(Rect rect)
        {
            // 1. 获取变换矩阵的逆矩阵
            var inverse = transform.Inverse;

            //转换后的矩形（逻辑坐标）  -> 也就是没有放大缩小框选的位置大小
            Rect logicalRect;

            // 2. 将屏幕坐标转换为逻辑坐标
            if (inverse != null)
            {
                var topLeft = inverse.Transform(rect.TopLeft);
                var bottomRight = inverse.Transform(rect.BottomRight);
                logicalRect = new Rect(topLeft, bottomRight);
            }
            else
            {
                logicalRect = rect;
            }

            //循环遍历 存储了每个Unit和它的位置边界 字典
            foreach (var kvp in unitBoundsMap)
            {
                //检查"框选矩形"和"Unit矩形"是否有重叠（相交） 
                if (logicalRect.IntersectsWith(kvp.Value) && kvp.Key != null && kvp.Key.IsActive)
                {
                    SelectedUnitLists.Add(kvp.Key);
                }
            }
            SelectDieCount = SelectedUnitLists.Count();
        }

        /// <summary>
        /// 清除所有选择
        /// </summary>
        private void ClearSelection()
        {
            SelectedUnitLists.Clear();
            SelectUnit = null;
        }

        /// <summary>
        /// 重置视图（缩放和偏移）
        /// </summary>
        public void ResetView()
        {
            scale = 1.0;
            offset = new PoInt(0, 0);
            UpdateTransform();
        }

        /// <summary>
        /// 更新变换矩阵
        /// </summary>
        private void UpdateTransform()
        {
            var matrix = Matrix.Identity;
            matrix.Scale(scale, scale);
            matrix.Translate(offset.X, offset.Y);
            transform = new MatrixTransform(matrix);

            // 应用变换
            backgroundVisual.Transform = transform;
            unitVisual.Transform = transform;
            selectionVisual.Transform = transform;
            hoverVisual.Transform = transform;
        }

        /// <summary>
        /// 刷新显示
        /// </summary>
        public void Refresh()
        {
            DrawUnits();
            DrawSelection();
        }

        #endregion

    }
}