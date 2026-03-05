using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Emgu.CV;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Map;
using JZNB.AOI.Controls.ViewModels.Warpage;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.Map;
using JZNB.AOI.Model.RecipeModel;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace JZNB.AOI.Controls.ViewModels.Map.HeatMapAndDotMap
{
    public partial class DotMapViewModel : ViewModelBase
    {
        private const int CenterX = 300;
        private const int CenterY = 300;
        private const int Radius = 300;
        private int _excircleAngle = 45;
        private bool isClickEnable = false;

        /// <summary>
        /// Canvas 项目集合（UI绑定的核心集合）
        /// </summary>
        [ObservableProperty]
        public ObservableCollection<ShapeBase> canvasItems = new();

        // 可视化元素集合
        [ObservableProperty]
        private ObservableCollection<CircleModel> circles = new();

        [ObservableProperty]
        private TooltipViewModel tooltip = new();

        public ObservableCollection<LineModel> Lines { get; } = new ObservableCollection<LineModel>();
        public ObservableCollection<LabelModel> Labels { get; } = new ObservableCollection<LabelModel>();
        public ObservableCollection<LabelModel> ValueLabels { get; } = new ObservableCollection<LabelModel>();
        public ObservableCollection<DotModel> Points { get; } = new ObservableCollection<DotModel>();

        // 当前悬停的点
        private DotModel _hoveredPoint;
        public DotModel HoveredPoint
        {
            get => _hoveredPoint;
            set
            {
                // 先取消之前悬停点的状态
                if (_hoveredPoint != null)
                {
                    _hoveredPoint.IsHovered = false;
                    // 手动触发属性变更，更新位置
                    OnPropertyChanged(nameof(CanvasItems));
                }

                _hoveredPoint = value;

                if (_hoveredPoint != null)
                {
                    _hoveredPoint.IsHovered = true;
                    // 手动触发属性变更，更新位置
                    OnPropertyChanged(nameof(CanvasItems));
                    OnTooltipUpdated();
                }
                else
                {
                    HideTooltip();
                }
                OnPropertyChanged();
            }
        }

        // 提示框相关
        private string _tooltipText;
        public string TooltipText
        {
            get => _tooltipText;
            set { _tooltipText = value; OnPropertyChanged(); }
        }

        private Point _tooltipPosition;
        public Point TooltipPosition
        {
            get => _tooltipPosition;
            set { _tooltipPosition = value; OnPropertyChanged(); }
        }

        private bool _isTooltipVisible;
        public bool IsTooltipVisible
        {
            get => _isTooltipVisible;
            set { _isTooltipVisible = value; OnPropertyChanged(); }
        }

        private double _scale = 1.0;
        public double Scale
        {
            get => _scale;
            set
            {
                _scale = Math.Clamp(value, 0.5, 10.0);
                OnPropertyChanged();
            }
        }
        [ObservableProperty]
        private double _translateX;

        [ObservableProperty]
        private double _translateY;

        [ObservableProperty]
        private bool _isPanning;


        public DotMapViewModel()
        {
            UpdateTTVMap();
        }

        #region 外部调用 公共
        /// <summary>
        /// 更新图
        /// </summary>
        public void UpdateTTVMap()
        {
            try
            {
                ClearAllShapes();
                DrawBaseMap();

            }
            catch (Exception ex)
            {
                LogService.Instance.Warn($"更新TTVMap异常:{ex.Message}");
            }
        }

        /// <summary>
        /// 更新点
        /// </summary>
        /// <param name="pointIndex">点索引</param>
        /// <param name="isMeasured">是否测量</param>
        /// <param name="value">测量值</param>
        public void UpdateDot(int pointIndex, bool isMeasured, double value)
        {
            var targetPoint = Points.FirstOrDefault(p => p.Id == pointIndex);
            var text = ValueLabels.FirstOrDefault(p => p.Id == pointIndex);
            if (targetPoint != null)
            {
                targetPoint.IsMeasure = true;
                targetPoint.IsSelected = true;
            }

            if (text != null)
                text.Text = Math.Round(value, 5).ToString();
        }

        /// <summary>
        /// 删除全部形状
        /// </summary>
        public void ClearAllShapes()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                CanvasItems.Clear();
                Circles.Clear();
                ValueLabels.Clear();
                //Lines.Clear();
                //Labels.Clear();
                Points.Clear();
                HideTooltip();
                SyncAllShapesToCanvas();
                HoveredPoint = null;
            });
        }

        /// <summary>
        /// 绘制同心圆
        /// </summary>
        public void DrawConcentricCircles(double radii)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (radii < Radius) // 确保不超出外圆
                {

                    // 添加同心圆
                    var concentricCircle = new CircleModel
                    {
                        X = CenterX,
                        Y = CenterY,
                        Radius = radii,
                        Stroke = Brushes.Gray,
                        StrokeThickness = 1,
                        IsDashed = true,  // 同心圆虚线
                        Fill = new SolidColorBrush(Color.FromArgb(10, 135, 206, 250)), // 更透明的填充
                        ZIndex = 1
                    };

                    Circles.Add(concentricCircle);
                    CanvasItems.Add(concentricCircle);
                }
            });
        }

        /// <summary>
        /// 绘制圆上的点
        /// </summary>
        public void DrawCircleDot(double radii, double angleSpace)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                for (int i = 0; i < 360 / angleSpace; i++)
                {
                    double angle = i * angleSpace;
                    double radians = angle * Math.PI / 180;

                    double x = CenterX + radii * Math.Cos(radians);
                    double y = CenterY + radii * Math.Sin(radians);

                    var point = new DotModel
                    {
                        Id = Points.Count,
                        X = x,
                        Y = y,
                        Radius = radii,
                        Angle = angle,
                        IsSelected = true,
                        Size = 8,
                        HoverSize = 12,
                        ZIndex = 20
                    };

                    Points.Add(point);
                    CanvasItems.Add(point);
                    DrawValueLable(x, y);
                }
            });
        }

        /// <summary>
        /// 绘制随机点
        /// </summary>
        /// <param name="x"></param>
        /// <param name="y"></param>
        public void DrawRandomDot(double x, double y)
        {
            var dot = new DotModel
            {
                Id = Points.Count,
                X = x,
                Y = y,
                IsSelected = true,
                Size = 8,
                HoverSize = 12,
                ZIndex = 20
            };

            Points.Add(dot);
            CanvasItems.Add(dot);
            DrawValueLable(x, y);
        }

        /// <summary>
        /// 删除随机点
        /// </summary>
        /// <param name="index"></param>
        public void DeleteRandomDot(int index)
        {
            var targetPoint = Points.FirstOrDefault(p => p.Id == index);
            var lable = ValueLabels.FirstOrDefault(p => p.Id == index);
            if (targetPoint != null)
            {
                CanvasItems.Remove(targetPoint);
                Points.Remove(targetPoint);
            }
            if (lable != null)
            {
                CanvasItems.Remove(lable);
                ValueLabels.Remove(lable);
            }
            for (int i = 0; i < Points.Count; i++)
            {
                Points[i].Id = i;
                ValueLabels[i].Id = i;
            }

        }
        #endregion

        #region 内部调用 私有

        /// <summary>
        /// 将所有图形集合同步到UI绑定的CanvasItems
        /// </summary>
        private void SyncAllShapesToCanvas()
        {
            DrawExcircle();
            // 添加同心圆形
            foreach (var circle in Circles)
            {
                CanvasItems.Add(circle);
            }

            // 添加线段
            foreach (var line in Lines)
            {
                CanvasItems.Add(line);
            }

            // 添加标签
            foreach (var label in Labels)
            {
                CanvasItems.Add(label);
            }

            // 添加测量点
            foreach (var point in Points)
            {
                CanvasItems.Add(point);
            }
        }

        /// <summary>
        /// 绘制测量值标签
        /// </summary>
        /// <param name="x"></param>
        /// <param name="y"></param>
        private void DrawValueLable(double x, double y)
        {
            // 计算标签位置（稍微偏移点的位置，避免重叠）
            double labelOffset = 0; // 标签偏移量
            double labelX = x + labelOffset;

            double labelY = y + labelOffset;

            // 创建值标签
            var valueLabel = new LabelModel
            {
                Id = ValueLabels.Count,
                X = labelX,
                Y = labelY,
                Text = "0.0",
                FontSize = 2,
                FontWeight = FontWeights.Black,
                Stroke = Brushes.Black,
                //Fill = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)), // 半透明白色背景
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top,
                Rotation = 45,
                ZIndex = 21 // 比点稍微高一点，确保显示在点上面
            };

            ValueLabels.Add(valueLabel);
            CanvasItems.Add(valueLabel);
        }

        /// <summary>
        /// 绘制基本形状
        /// </summary>
        private void DrawBaseMap()
        {
            DrawExcircle();              // 绘制外圆
            DrawAngleLines();             // 绘制角度线
            DrawAngleLabels();            // 绘制角度标签
            //DrawCenterPoint();            // 绘制圆心
            DrawAxisMarkers();            // 绘制坐标轴标记点
        }

        /// <summary>
        /// 绘制外圆
        /// </summary>
        private void DrawExcircle()
        {

            Application.Current.Dispatcher.Invoke(() =>
            {
                var excircle = new CircleModel
                {
                    X = CenterX,  // 圆心X坐标
                    Y = CenterY,  // 圆心Y坐标
                    Radius = Radius,
                    Stroke = Brushes.Black,
                    StrokeThickness = 2,
                    Fill = new SolidColorBrush(Color.FromArgb(30, 135, 206, 250)), // 半透明浅蓝色
                    IsDashed = false,
                    ZIndex = 0
                };

                Circles.Add(excircle);
                CanvasItems.Add(excircle);
            });
        }

        /// <summary>
        /// 绘制圆心
        /// </summary>
        private void DrawCenterPoint()
        {
            var centerPoint = new CircleModel
            {
                X = CenterX,
                Y = CenterY,
                Radius = 5,
                Fill = Brushes.Red,
                Stroke = Brushes.DarkRed,
                StrokeThickness = 1,
                IsDashed = false,
                ZIndex = 10
            };

            Circles.Add(centerPoint);
        }

        /// <summary>
        /// 绘制角度线（直径/半径线）
        /// </summary>
        private void DrawAngleLines()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                for (int angle = 0; angle < 360; angle += _excircleAngle)
                {
                    double radians = angle * Math.PI / 180;

                    // 计算圆上的点坐标（绝对坐标）
                    double endX = CenterX + Radius * Math.Cos(radians);
                    double endY = CenterY + Radius * Math.Sin(radians);

                    var line = new LineModel
                    {
                        X = CenterX,        // 起点X（圆心）
                        Y = CenterY,        // 起点Y（圆心）
                        X2 = endX,          // 终点X（圆上的点）
                        Y2 = endY,          // 终点Y（圆上的点）
                        Stroke = Brushes.Gray,
                        StrokeThickness = 1,
                        ZIndex = 2
                    };

                    // 特殊角度颜色和样式
                    if (angle % 90 == 0)
                    {
                        line.Stroke = Brushes.Blue;
                        line.StrokeThickness = 1.5;
                    }
                    else if (angle % 45 == 0)
                    {
                        line.Stroke = Brushes.Green;
                        line.StrokeThickness = 1.2;
                    }
                    else
                    {
                        // 其他角度使用虚线
                        line.StrokeDashArray = new DoubleCollection(new double[] { 3, 3 });
                    }

                    Lines.Add(line);

                    CanvasItems.Add(line);
                }
            });


        }

        /// <summary>
        /// 绘制角度标签
        /// </summary>
        private void DrawAngleLabels()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                Labels.Clear();
                for (int angle = 0; angle < 360; angle += _excircleAngle)
                {
                    double radians = angle * Math.PI / 180;
                    double labelDistance = 320;

                    // 基础位置
                    double x = CenterX + labelDistance * Math.Cos(radians);
                    double y = CenterY + labelDistance * Math.Sin(radians);

                    // 根据角度微调位置
                    double offsetX = 0, offsetY = 0;

                    if (angle == 0)
                    {
                        offsetX = 3;
                    }
                    else if (angle == 90)
                    {
                        offsetY = 3;
                    }
                    else if (angle == 180)
                    {
                        offsetX = -3;
                    }
                    else if (angle == 270)
                    {

                        offsetY = -3;
                    }
                    else if (angle > 0 && angle < 180)
                    {

                        offsetY = 10;
                    }

                    else
                    {
                        offsetY = -10;
                    }

                    // 创建标签，但使用带有偏移量的位置
                    var label = new LabelModel
                    {
                        X = x + offsetX,
                        Y = y + offsetY,
                        Text = $"{angle}°",
                        FontSize = 12,
                        FontWeight = FontWeights.Bold,
                        Stroke = Brushes.Black,
                        Fill = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)),
                        HorizontalAlignment = HorizontalAlignment.Center,
                        ZIndex = 5
                    };

                    Labels.Add(label);
                    CanvasItems.Add(label);
                }
            });
        }

        /// <summary>
        /// 绘制坐标轴标记点（0°, 90°, 180°, 270°）
        /// </summary>
        private void DrawAxisMarkers()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                int[] axisAngles = { 0, 90, 180, 270 };

                foreach (int angle in axisAngles)
                {
                    double radians = angle * Math.PI / 180;
                    double pointX = CenterX + Radius * Math.Cos(radians);
                    double pointY = CenterY + Radius * Math.Sin(radians);

                    var markPoint = new CircleModel
                    {
                        X = pointX,
                        Y = pointY,
                        Radius = 4,
                        Fill = Brushes.Blue,
                        Stroke = Brushes.DarkBlue,
                        StrokeThickness = 1,
                        IsDashed = false,
                        ZIndex = 6
                    };

                    Circles.Add(markPoint);
                    CanvasItems.Add(markPoint);
                }
            });
        }
        #endregion

        #region 界面交互
        //[RelayCommand]
        private void OnPointClicked(DotModel point)
        {
            if (!isClickEnable || point == null) return;

            point.IsSelected = !point.IsSelected;

            UpdateTooltip(point);
        }
        //[RelayCommand]
        private void OnPointMouseEnter(DotModel point)
        {
            if (point == null) return;

            HoveredPoint = point;


            double tooltipX = point.X + 20;
            double tooltipY = point.Y - 30;

            // 确保提示框在可视范围内
            tooltipX = Math.Max(10, Math.Min(tooltipX, 550));
            tooltipY = Math.Max(10, Math.Min(tooltipY, 550));

            // 使用新的 Tooltip 对象
            Tooltip.X = tooltipX;
            Tooltip.Y = tooltipY;
            UpdateTooltip(point);
        }
        //[RelayCommand]
        private void OnPointMouseLeave(DotModel point)
        {
            if (point == null) return;
            HoveredPoint = null;
            Tooltip.IsVisible = false;
        }

        private void UpdateTooltip(DotModel point)
        {
            Tooltip.Content = $"点 #{point.Id}\n" +
                         $"半径: {point.Radius:F1}\n" +
                         $"角度: {point.Angle:F1}°\n" +
                         $"坐标: ({point.X:F1}, {point.Y:F1})\n" +
                         $"状态: {(point.IsSelected ? "已选" : "未选")}";

            double size = 100;
            if (point.X + size > 600)
            {
                Tooltip.X = point.X - size - 20;
            }
            else
                Tooltip.X = point.X + 20;
            Tooltip.Y = point.Y;
            Tooltip.IsVisible = true;

        }

        private void HideTooltip()
        {
            IsTooltipVisible = false;
            TooltipText = string.Empty;
        }

        private void OnTooltipUpdated()
        {
            if (HoveredPoint != null)
            {
                UpdateTooltip(HoveredPoint);
            }
            TooltipUpdated?.Invoke();
        }
        #endregion

        #region 辅助方法

        // 选中点统计
        public int GetSelectedPointCount() => Points.Count(p => p.IsSelected);

        // 获取选中的点
        public List<DotModel> GetSelectedPoints() => Points.Where(p => p.IsSelected).ToList();

        // 根据半径获取选中的点
        public List<DotModel> GetSelectedPointsByRadius(double radius)
            => Points.Where(p => p.IsSelected && Math.Abs(p.Radius - radius) < 0.1).ToList();

        // 根据角度范围获取选中的点
        public List<DotModel> GetSelectedPointsByAngleRange(double startAngle, double endAngle)
            => Points.Where(p => p.IsSelected && p.Angle >= startAngle && p.Angle <= endAngle).ToList();
        #endregion

        // 提示框更新事件
        public event Action TooltipUpdated;
    }
}
