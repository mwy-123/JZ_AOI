using CommunityToolkit.Mvvm.ComponentModel;
using HalconDotNet;
using JZNB.AOI.Algo.Structs;
using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using System;
using System.Linq;
using System.Windows.Media;  // ★ 添加引用

namespace JZNB.AOI.Model.Camera
{
    /// <summary>
    /// ROI项目 - 支持可见性控制
    /// </summary>
    public partial class RoiItem : ObservableObject, IDisposable
    {
        #region 基本属性

        /// <summary>
        /// ROI名称
        /// </summary>
        [ObservableProperty]
        private string _name = string.Empty;

        /// <summary>
        /// ROI类型
        /// </summary>
        [ObservableProperty]
        private RoiType roitype = RoiType.None;

        /// <summary>
        /// 显示颜色（Halcon颜色名称）
        /// </summary>
        [ObservableProperty]
        private string _color = "green";

        /// <summary>
        /// 是否可见
        /// </summary>
        [ObservableProperty]
        private bool _isVisible = true;

        /// <summary>
        /// 是否选中
        /// </summary>
        [ObservableProperty]
        private bool _isSelected;

        /// <summary>
        /// 线宽
        /// </summary>
        [ObservableProperty]
        private int _lineWidth = 2;

        /// <summary>
        /// 备注
        /// </summary>
        [ObservableProperty]
        private string _description = string.Empty;

        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime CreatedTime { get; set; } = DateTime.Now;

        #endregion

        #region 颜色相关属性

        /// <summary>
        /// Halcon颜色名称到WPF颜色的映射字典
        /// </summary>
        private static readonly Dictionary<string, Color> HalconColorMap = new(StringComparer.OrdinalIgnoreCase)
        {
            { "green", Colors.Green },
            { "red", Colors.Red },
            { "blue", Colors.Blue },
            { "yellow", Colors.Yellow },
            { "cyan", Colors.Cyan },
            { "magenta", Colors.Magenta },
            { "orange", Colors.Orange },
            { "white", Colors.White },
            { "black", Colors.Black },
            { "pink", Colors.Pink },
            { "coral", Colors.Coral },
            { "lime", Colors.Lime },
            { "gold", Colors.Gold },
            { "violet", Colors.Violet },
            { "navy", Colors.Navy },
            { "olive", Colors.Olive }
        };

        /// <summary>
        /// 获取WPF颜色（用于UI绑定）
        /// </summary>
        public Color WpfColor => GetWpfColorFromHalconColor(Color);

        /// <summary>
        /// 获取WPF画刷（用于UI绑定）
        /// </summary>
        public SolidColorBrush ColorBrush => new SolidColorBrush(WpfColor);

        /// <summary>
        /// 将Halcon颜色名称转换为WPF颜色
        /// </summary>
        /// <param name="halconColor">Halcon颜色名称</param>
        /// <returns>WPF颜色</returns>
        private static Color GetWpfColorFromHalconColor(string halconColor)
        {
            if (string.IsNullOrEmpty(halconColor))
                return Colors.Green;

            // 检查是否是十六进制颜色 (#RRGGBB)
            if (halconColor.StartsWith("#") && halconColor.Length == 7)
            {
                try
                {
                    return (Color)ColorConverter.ConvertFromString(halconColor);
                }
                catch
                {
                    return Colors.Green;
                }
            }

            // 查找预设颜色
            if (HalconColorMap.TryGetValue(halconColor, out var color))
            {
                return color;
            }

            return Colors.Green;
        }

        /// <summary>
        /// 当颜色属性变更时，通知相关属性更新
        /// </summary>
        partial void OnColorChanged(string value)
        {
            // 通知UI更新颜色相关的绑定属性
            OnPropertyChanged(nameof(WpfColor));
            OnPropertyChanged(nameof(ColorBrush));
        }

        #endregion

        #region Halcon区域对象

        /// <summary>
        /// Halcon Region对象
        /// </summary>
        public HObject? Region { get; set; }

        #endregion

        #region 矩形参数 (Rectangle)

        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }

        #endregion

        #region 旋转矩形/圆/椭圆参数

        /// <summary>
        /// 中心点行坐标
        /// </summary>
        public double Row { get; set; }

        /// <summary>
        /// 中心点列坐标
        /// </summary>
        public double Col { get; set; }

        /// <summary>
        /// 旋转角度（弧度）
        /// </summary>
        public double Phi { get; set; }

        /// <summary>
        /// 旋转矩形半长1
        /// </summary>
        public double Length1 { get; set; }

        /// <summary>
        /// 旋转矩形半长2
        /// </summary>
        public double Length2 { get; set; }

        /// <summary>
        /// 圆形半径
        /// </summary>
        public double Radius { get; set; }

        /// <summary>
        /// 椭圆半径1
        /// </summary>
        public double Radius1 { get; set; }

        /// <summary>
        /// 椭圆半径2
        /// </summary>
        public double Radius2 { get; set; }

        #endregion

        #region 多边形参数

        /// <summary>
        /// 多边形顶点行坐标数组
        /// </summary>
        public double[]? Rows { get; set; }

        /// <summary>
        /// 多边形顶点列坐标数组
        /// </summary>
        public double[]? Cols { get; set; }

        #endregion

        #region 计算属性

        /// <summary>
        /// 获取ROI中心点行坐标
        /// </summary>
        public double CenterRow
        {
            get
            {
                switch (Roitype)
                {
                    case RoiType.Rectangle:
                        return Y + Height / 2;
                    case RoiType.RotatedRectangle:
                    case RoiType.Circle:
                    case RoiType.Ellipse:
                        return Row;
                    case RoiType.Polygon:
                        if (Rows != null && Rows.Length > 0)
                        {
                            return Rows.Average();
                        }
                        goto default;
                    case RoiType.FreeRegion:
                        var center = GetRegionCenter();
                        return center.row;
                    default:
                        return 0;
                }
            }
        }

        /// <summary>
        /// 获取ROI中心点列坐标
        /// </summary>
        public double CenterCol
        {
            get
            {
                switch (Roitype)
                {
                    case RoiType.Rectangle:
                        return X + Width / 2;
                    case RoiType.RotatedRectangle:
                    case RoiType.Circle:
                    case RoiType.Ellipse:
                        return Col;
                    case RoiType.Polygon:
                        if (Cols != null && Cols.Length > 0)
                        {
                            return Cols.Average();
                        }
                        goto default;
                    case RoiType.FreeRegion:
                        var center = GetRegionCenter();
                        return center.col;
                    default:
                        return 0;
                }
            }
        }

        /// <summary>
        /// 获取矩形的主轴(长边)
        /// </summary>
        /// <returns></returns>
        public double GetLength1()
        {
            switch (Roitype)
            {
                case RoiType.Rectangle:
                    return Width / 2.0;
                case RoiType.RotatedRectangle:
                    return Length1;
                default:
                    return 0;
            }
        }

        /// <summary>
        /// 获取矩形的副轴(短边)
        /// </summary>
        /// <returns></returns>
        public double GetLength2()
        {
            switch (Roitype)
            {
                case RoiType.Rectangle:
                    return Height / 2.0;
                case RoiType.RotatedRectangle:
                    return Length2;
                default:
                    return 0;
            }
        }


        /// <summary>
        /// 获取ROI的弧度值
        /// </summary>
        /// <returns></returns>
        public double GetPhi()
        {
            HTuple phi = new HTuple();
            try
            {
                switch (Roitype)
                {
                    case RoiType.None:
                        return double.NaN;
                    case RoiType.Rectangle:
                        HOperatorSet.OrientationRegion(Region, out  phi);
                        return phi.D;
                    case RoiType.RotatedRectangle:
                    case RoiType.CaliperRectangle:
                        return Phi;
                    case RoiType.Circle:
                    case RoiType.CaliperCircle:
                    case RoiType.Ellipse:
                        return Phi;
                    case RoiType.Polygon:
                    case RoiType.FreeRegion:
                        return GetOrientationFromRegion();
                    default:
                        return double.NaN;
                }
            }
            catch (Exception ex)
            {
                LogService.Instance.Error("ex");
                return double.NaN;
            }
            finally
            {
                phi.Dispose();
            }
        }

        /// <summary>
        /// 获取ROI面积
        /// </summary>
        public double Area
        {
            get
            {
                if (Region == null) return 0;
                try
                {
                    HOperatorSet.AreaCenter(Region, out HTuple area, out _, out _);
                    return area.D;
                }
                catch
                {
                    return 0;
                }
            }
        }

        /// <summary>
        /// 显示名称（包含可见性状态）
        /// </summary>
        public string DisplayName => $"{Name} {(IsVisible ? "" : "[隐藏]")}";

        /// <summary>
        /// 类型显示名称
        /// </summary>
        public string TypeDisplayName
        {
            get
            {
                return Roitype switch
                {
                    RoiType.None => "无",
                    RoiType.Rectangle => "矩形",
                    RoiType.RotatedRectangle => "旋转矩形",
                    RoiType.Circle => "圆形",
                    RoiType.Ellipse => "椭圆",
                    RoiType.Polygon => "多边形",
                    RoiType.FreeRegion => "自由区域",
                    _ => "未知"
                };
            }
        }

        #endregion

        #region 方法

        /// <summary>
        /// 从Region对象计算方向角度
        /// </summary>
        private double GetOrientationFromRegion()
        {
            if (Region == null)
            {
                // 尝试先重建Region
                if (!RebuildRegion() || Region == null)
                    return 0;
            }
            try
            {
                // 方式1：直接获取区域方向
                HOperatorSet.OrientationRegion(Region, out HTuple phi);
                return phi.D;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"获取Region方向失败: {ex.Message}");
                return 0;
            }
        }

        /// <summary>
        /// 获取Region中心点
        /// </summary>
        private (double row, double col) GetRegionCenter()
        {
            if (Region == null) return (0, 0);

            try
            {
                HOperatorSet.AreaCenter(Region, out _, out HTuple row, out HTuple col);
                return (row.D, col.D);
            }
            catch
            {
                return (0, 0);
            }
        }

        /// <summary>
        /// 重建Region对象
        /// </summary>
        /// <returns>是否成功重建</returns>
        public bool RebuildRegion()
        {
            try
            {
                // 释放旧的Region
                Region?.Dispose();
                Region = null;

                switch (Roitype)
                {
                    case RoiType.Rectangle:
                        HOperatorSet.GenRectangle1(out HObject rect1, Y, X, Y + Height, X + Width);
                        Region = rect1;
                        break;

                    case RoiType.RotatedRectangle:
                        HOperatorSet.GenRectangle2(out HObject rect2, Row, Col, Phi, Length1, Length2);
                        Region = rect2;
                        break;

                    case RoiType.Circle:
                        HOperatorSet.GenCircle(out HObject circle, Row, Col, Radius);
                        Region = circle;
                        break;

                    case RoiType.Ellipse:
                        HOperatorSet.GenEllipse(out HObject ellipse, Row, Col, Phi, Radius1, Radius2);
                        Region = ellipse;
                        break;

                    case RoiType.Polygon:
                        if (Rows != null && Cols != null && Rows.Length > 0 && Cols.Length > 0)
                        {
                            HOperatorSet.GenRegionPolygon(out HObject polygon, new HTuple(Rows), new HTuple(Cols));
                            Region = polygon;
                        }
                        break;

                    case RoiType.FreeRegion:
                        // FreeRegion 不支持从参数重建，需要从文件加载
                        return false;

                    default:
                        return false;
                }

                return Region != null;
            }
            catch (Exception ex)
            {
                LogService.Instance.Error($"重建ROI Region失败: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// 克隆ROI
        /// </summary>
        /// <returns>克隆的ROI对象</returns>
        public RoiItem Clone()
        {
            var clone = new RoiItem
            {
                Name = this.Name + "_Copy",
                Roitype = this.Roitype,
                Color = this.Color,
                IsVisible = this.IsVisible,
                LineWidth = this.LineWidth,
                Description = this.Description,
                X = this.X,
                Y = this.Y,
                Width = this.Width,
                Height = this.Height,
                Row = this.Row,
                Col = this.Col,
                Phi = this.Phi,
                Length1 = this.Length1,
                Length2 = this.Length2,
                Radius = this.Radius,
                Radius1 = this.Radius1,
                Radius2 = this.Radius2,
                Rows = this.Rows?.ToArray(),
                Cols = this.Cols?.ToArray(),
                CreatedTime = DateTime.Now
            };

            // 重建Region
            if (Roitype == RoiType.FreeRegion && Region != null)
            {
                // FreeRegion需要复制Region对象
                clone.Region = Region.CopyObj(1, -1);
            }
            else
            {
                clone.RebuildRegion();
            }

            return clone;
        }

        /// <summary>
        /// 检查点是否在ROI内
        /// </summary>
        /// <param name="row">点的行坐标</param>
        /// <param name="col">点的列坐标</param>
        /// <returns>是否在ROI内</returns>
        public bool ContainsPoint(double row, double col)
        {
            if (Region == null) return false;

            try
            {
                HOperatorSet.TestRegionPoint(Region, row, col, out HTuple isInside);
                return isInside.I == 1;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 获取ROI的边界框
        /// </summary>
        /// <returns>边界框 (Row1, Col1, Row2, Col2)</returns>
        public (double Row1, double Col1, double Row2, double Col2) GetBoundingBox()
        {
            if (Region == null) return (0, 0, 0, 0);

            try
            {
                HOperatorSet.SmallestRectangle1(Region, out HTuple r1, out HTuple c1, out HTuple r2, out HTuple c2);
                return (r1.D, c1.D, r2.D, c2.D);
            }
            catch
            {
                return (0, 0, 0, 0);
            }
        }

        /// <summary>
        /// 移动ROI
        /// </summary>
        /// <param name="deltaRow">行偏移量</param>
        /// <param name="deltaCol">列偏移量</param>
        public void Move(double deltaRow, double deltaCol)
        {
            switch (Roitype)
            {
                case RoiType.Rectangle:
                    // 移动仅需修改左上角坐标（X/Y），宽高不变（因为整体平移）
                    Y += (int)deltaRow;  
                    X += (int)deltaCol;
                    break;

                case RoiType.RotatedRectangle:
                case RoiType.Circle:
                case RoiType.Ellipse:
                    Row += deltaRow;
                    Col += deltaCol;
                    break;

                case RoiType.Polygon:
                    if (Rows != null && Cols != null)
                    {
                        for (int i = 0; i < Rows.Length; i++)
                        {
                            Rows[i] += deltaRow;
                        }
                        for (int i = 0; i < Cols.Length; i++)
                        {
                            Cols[i] += deltaCol;
                        }
                    }
                    break;

                case RoiType.FreeRegion:
                    if (Region != null)
                    {
                        HOperatorSet.MoveRegion(Region, out HObject movedRegion, (int)deltaRow, (int)deltaCol);
                        Region.Dispose();
                        Region = movedRegion;
                        return;
                    }
                    break;
            }

            RebuildRegion();
        }

        /// <summary>
        /// 缩放ROI
        /// </summary>
        /// <param name="scaleRow">行方向缩放因子</param>
        /// <param name="scaleCol">列方向缩放因子</param>
        public void Scale(double scaleRow, double scaleCol)
        {
            switch (Roitype)
            {
                case RoiType.Rectangle:
                    // 1. 计算中心点（和原逻辑等价：centerRow=(Row1+Row2)/2，centerCol=(Col1+Col2)/2）
                    double centerRow = Y + Height / 2.0;    // 等价于 (Y + (Y+Height))/2
                    double centerCol = X + Width / 2.0;     // 等价于 (X + (X+Width))/2

                    // 2. 计算缩放后的半高/半宽（原逻辑：halfHeight=(Row2-Row1)/2*scaleRow，halfWidth=(Col2-Col1)/2*scaleCol）
                    double halfHeight = (Height / 2.0) * scaleRow;  // Row2-Row1 = Height
                    double halfWidth = (Width / 2.0) * scaleCol;    // Col2-Col1 = Width

                    // 3. 重新计算缩放后的左上角坐标（X/Y）和宽高（Width/Height）
                    // 原逻辑：Row1 = 中心点 - 半高 → 对应 Y = 中心点 - 半高
                    // 原逻辑：Row2 = 中心点 + 半高 → 对应 Height = (中心点 + 半高) - (中心点 - 半高) = 2*半高
                    Y =(int)( centerRow - halfHeight);
                    Height =(int)( 2 * halfHeight);

                    // 列方向同理
                    X = (int) (centerCol - halfWidth);
                    Width =(int) (2 * halfWidth);
                    break;

                case RoiType.RotatedRectangle:
                    Length1 *= scaleCol;
                    Length2 *= scaleRow;
                    break;

                case RoiType.Circle:
                    Radius *= Math.Max(scaleRow, scaleCol);
                    break;

                case RoiType.Ellipse:
                    Radius1 *= scaleCol;
                    Radius2 *= scaleRow;
                    break;

                case RoiType.Polygon:
                    if (Rows != null && Cols != null)
                    {
                        double polyCenter = Rows.Average();
                        double polyColCenter = Cols.Average();
                        for (int i = 0; i < Rows.Length; i++)
                        {
                            Rows[i] = polyCenter + (Rows[i] - polyCenter) * scaleRow;
                        }
                        for (int i = 0; i < Cols.Length; i++)
                        {
                            Cols[i] = polyColCenter + (Cols[i] - polyColCenter) * scaleCol;
                        }
                    }
                    break;

                case RoiType.FreeRegion:
                    if (Region != null)
                    {
                        HOperatorSet.ZoomRegion(Region, out HObject zoomedRegion, scaleRow, scaleCol);
                        Region.Dispose();
                        Region = zoomedRegion;
                        return;
                    }
                    break;
            }

            RebuildRegion();
        }

        public JZRect GetRectROI()
        {
            var rect = new JZRect();
            rect.x = (int)X;
            rect.y = (int)Y;
            rect.width = (int)Width;
            rect.height = (int)Height;
            return rect;
        }


        /// <summary>
        /// 深拷贝数组
        /// </summary>
        private static double[]? DeepCopyArray(double[]? source)
        {
            if (source == null) return null;

            var copy = new double[source.Length];
            Array.Copy(source, copy, source.Length);
            return copy;
        }

        /// <summary>
        /// 深拷贝 HObject
        /// </summary>
        private static HObject? DeepCopyHObject(HObject? source)
        {
            if (source == null || !source.IsInitialized())
                return null;

            try
            {
                HOperatorSet.CopyObj(source, out HObject copy, 1, -1);
                return copy;
            }
            catch (HalconException ex)
            {
                LogService.Instance.Error($"深拷贝HObject失败: {ex.GetErrorMessage()}");
                return null;
            }
        }

        #endregion

        #region IDisposable

        private bool _disposed;

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        /// <param name="disposing">是否释放托管资源</param>
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                Region?.Dispose();
                Region = null;
            }

            _disposed = true;
        }

        /// <summary>
        /// 析构函数
        /// </summary>
        ~RoiItem()
        {
            Dispose(false);
        }

        #endregion

        #region 重写方法

        /// <summary>
        /// 转换为字符串
        /// </summary>
        public override string ToString()
        {
            return $"{Name} ({TypeDisplayName}) {(IsVisible ? "可见" : "隐藏")}";
        }

        /// <summary>
        /// 判断相等
        /// </summary>
        public override bool Equals(object? obj)
        {
            if (obj is RoiItem other)
            {
                return Name == other.Name && Roitype == other.Roitype;
            }
            return false;
        }

        /// <summary>
        /// 获取哈希码
        /// </summary>
        public override int GetHashCode()
        {
            return HashCode.Combine(Name, Roitype);
        }

        /// <summary>
        /// 深拷贝ROI
        /// </summary>
        /// <returns>深拷贝的ROI对象</returns>
        public RoiItem DeepCopy()
        {
            var copy = new RoiItem
            {
                // ===== 基本属性（值类型/不可变类型）=====
                Name = this.Name,
                Roitype = this.Roitype,
                Color = this.Color,
                IsVisible = this.IsVisible,
                IsSelected = this.IsSelected,  // ★ 之前漏掉了
                LineWidth = this.LineWidth,
                Description = this.Description,
                CreatedTime = this.CreatedTime,

                // ===== 矩形参数 =====
                X = this.X,
                Y = this.Y,
                Width = this.Width,
                Height = this.Height,

                // ===== 旋转矩形/圆/椭圆参数 =====
                Row = this.Row,
                Col = this.Col,
                Phi = this.Phi,
                Length1 = this.Length1,
                Length2 = this.Length2,
                Radius = this.Radius,
                Radius1 = this.Radius1,
                Radius2 = this.Radius2,

                // ===== 多边形参数（数组深拷贝）=====
                Rows = DeepCopyArray(this.Rows),
                Cols = DeepCopyArray(this.Cols)
            };

            // ===== Halcon Region 深拷贝 =====
            copy.Region = DeepCopyHObject(this.Region);

            return copy;
        }

        #endregion
    }
}