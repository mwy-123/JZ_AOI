using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Model.RecipeModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace JZNB.AOI.Model.Map
{
    /// <summary>
    /// 基础图形模型
    /// </summary>
    public class ShapeBase : ViewModelBase
    {
        public double X { get; set; }
        public double Y { get; set; }
        public Brush Stroke { get; set; } = Brushes.Black;

        public int ZIndex { get; set; } = 1;
        public double StrokeThickness { get; set; } = 1;
        public DoubleCollection? StrokeDashArray { get; set; }
        public Brush Fill { get; set; } = Brushes.Transparent;
    }

    /// <summary>
    /// 圆形模型
    /// </summary>
    public class CircleModel : ShapeBase
    {
        private double _radius;
        public double Radius
        {
            get => _radius;
            set
            {
                _radius = value;
                Diameter = value * 2;
            }
        }

        // 添加直径属性用于绑定
        public double Diameter { get; private set; }

        // 添加左上角X坐标计算属性
        public double Left => X - Radius;

        // 添加左上角Y坐标计算属性
        public double Top => Y - Radius;

        // 是否虚线（用于同心圆）
        public bool IsDashed { get; set; }

        public string? Label { get; set; }
    }

    /// <summary>
    /// 线段模型
    /// </summary>
    public class LineModel : ShapeBase
    {
        public double X2 { get; set; }
        public double Y2 { get; set; }
        // 相对坐标（相对于起点）
        public double RelativeX2 => X2 - X;
        public double RelativeY2 => Y2 - Y;
    }

    /// <summary>
    /// 文本标签模型
    /// </summary>
    public class LabelModel : ShapeBase
    {
        public int? Id { get; set; } = 0;
        private string _text = "0.0";
        public string Text
        {
            get => _text;
            set
            {
                _text = value;
                // 通知所有相关属性变更
                OnPropertyChanged(nameof(Text));
              
            }
        }
        //public string? Text { get; set; }
        public double FontSize { get; set; } = 12;
        public FontWeight FontWeight { get; set; } = FontWeights.Normal;
        public HorizontalAlignment HorizontalAlignment { get; set; } = HorizontalAlignment.Center;
        public VerticalAlignment VerticalAlignment { get; set; } = VerticalAlignment.Center;

        // 添加旋转角度属性
        public double Rotation { get; set; }

        // 估算文本大小（用于计算偏移）
        private double EstimatedWidth => (Text?.Length ?? 2) * FontSize * 0.6;
        private double EstimatedHeight => FontSize * 1.2;

        // 根据对齐方式计算 Left（使标签的中心或边缘在指定位置）
        public double Left
        {
            get
            {
                return HorizontalAlignment switch
                {
                    HorizontalAlignment.Left => X,
                    HorizontalAlignment.Right => X - EstimatedWidth,
                    HorizontalAlignment.Center or _ => X - EstimatedWidth / 2,
                };
            }
        }

        // Top 始终使用 Y - 高度的一半，使文本垂直居中
        public double Top => Y - EstimatedHeight / 2;
    }

    /// <summary>
    /// 点的数据类（关键修复：继承ShapeBase）
    /// </summary>
    public class DotModel : ShapeBase
    {
        public int Id { get; set; } = 0;
        public double Radius { get; set; } = 0.0;  // 所属圆的半径
        public double Angle { get; set; } = 0.0;   // 角度

        public bool IsMeasure = false;

        private bool _isSelected = true;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                _isSelected = value;
                // 自动更新颜色
                Fill = value ? (IsMeasure ? Brushes.Green : Brushes.Red) : Brushes.LightGray;
                Stroke = Brushes.LightGray;
                // 通知所有相关属性变更
                OnPropertyChanged(nameof(IsSelected));
                OnPropertyChanged(nameof(Fill));
                OnPropertyChanged(nameof(Stroke));
            }
        }

        public double Size { get; set; } = 8;
        public double HoverSize { get; set; } = 10;

        private bool _isHovered;
        public bool IsHovered
        {
            get => _isHovered;
            set
            {
                _isHovered = value;
                // 悬停时可以改变大小（如果需要）
            }
        }

        //  Left 计算属性：使点的中心在 X 位置
        public double Left => X - (IsHovered ? HoverSize : Size) / 2;

        //  Top 计算属性：使点的中心在 Y 位置
        public double Top => Y - (IsHovered ? HoverSize : Size) / 2;

        // 当前大小
        public double CurrentSize => IsHovered ? HoverSize : Size;
    }

    /// <summary>
    /// 提示信息
    /// </summary>
    public class TooltipModel : ViewModelBase
    {
        private bool _isVisible;
        public bool IsVisible
        {
            get => _isVisible;
            set { _isVisible = value; OnPropertyChanged(); }
        }

        private double _x;
        public double X
        {
            get => _x;
            set { _x = value; OnPropertyChanged(); }
        }

        private double _y;
        public double Y
        {
            get => _y;
            set { _y = value; OnPropertyChanged(); }
        }

        private string _content = string.Empty;
        public string Content
        {
            get => _content;
            set { _content = value; OnPropertyChanged(); }
        }
    }
}