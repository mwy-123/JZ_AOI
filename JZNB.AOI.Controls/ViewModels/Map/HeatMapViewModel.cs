using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace JZNB.AOI.Controls.ViewModels.Map
{
    public partial class HeatMapViewModel : ViewModelBase
    {
        private readonly int _width = 300;
        private readonly int _height = 300;
        private readonly double[,] _heatData;
        private readonly List<HeatPoint> _points = new();
        private readonly Random _rand = new();

        private CancellationTokenSource? _insertionCts;

        private List<FanRing> _fanRingList = new(); // 扇环列表（管理所有扇形区域）
        public HeatMapViewModel()
        {
            _heatData = new double[_height, _width];
            Radius = 12;
            Value = 1.0;
            UpdateHeatData();
            UpdateHeatmapBitmap();
        }

        #region Properties & Commands

        [ObservableProperty]
        private WriteableBitmap? heatmapBitmap;


        private int _radius;
        public int Radius { get => _radius; set { _radius = value; OnPropertyChanged(); } }

        private double _value;
        public double Value { get => _value; set { _value = value; OnPropertyChanged(); } }

        public int CircleCenterX => 150;
        public int CircleCenterY => 150;
        public int CircleRadius => Math.Min(_width, _height) / 2;

        #endregion

        #region 

        public void InsertPoint(Point point, double radius, double value, double weight = 1.0)
        {

            point.X = Math.Clamp(point.X, 0, _width - 1);
            point.Y = Math.Clamp(point.Y, 0, _height - 1);
            radius = Math.Max(1, Math.Min(Math.Max(_width, _height), radius));
            value = Math.Clamp(value, 0.0, 1.0);
            weight = Math.Max(0.0, weight);

            _points.Add(new HeatPoint(point.X, point.Y, radius, value, weight));
            UpdateHeatData();
            var wb = UpdateHeatmapBitmap();
            HeatmapBitmap = wb;

        }


        private void UpdateHeatData()
        {
            // 使用两个数组：一个存储累积值，一个存储累积权重
            double[,] accumulatedValues = new double[_height, _width];
            double[,] accumulatedWeights = new double[_height, _width];

            // 临时数组用于存储每个点的衰减权重
            double[,] pointWeights = new double[_height, _width];

            foreach (var pt in _points)
            {
                // 先重置点权重数组
                Array.Clear(pointWeights, 0, pointWeights.Length);

                double y0 = Math.Max(0, pt.Y - pt.Radius);
                double y1 = Math.Min(_height - 1, pt.Y + pt.Radius);
                double x0 = Math.Max(0, pt.X - pt.Radius);
                double x1 = Math.Min(_width - 1, pt.X + pt.Radius);

                double r2 = pt.Radius * pt.Radius;

                // 为当前点的所有像素计算衰减权重（高斯衰减）
                for (int yy = (int)y0; yy <= y1; yy++)
                {
                    double dy = yy - pt.Y;
                    for (int xx = (int)x0; xx <= x1; xx++)
                    {
                        double dx = xx - pt.X;
                        double distanceSquared = dx * dx + dy * dy;

                        if (distanceSquared <= r2)
                        {
                            // 计算距离衰减（1 - 距离/半径，中心权重最高）
                            double distance = Math.Sqrt(distanceSquared);
                            double normalizedDistance = distance / pt.Radius;

                            // 使用高斯衰减函数或线性衰减
                            double weightFactor = Math.Exp(-2.0 * normalizedDistance * normalizedDistance); // 高斯衰减
                                                                                                            // double weightFactor = 1.0 - normalizedDistance; // 线性衰减

                            double pixelWeight = weightFactor * pt.Weight;

                            // 累加
                            accumulatedValues[yy, xx] += pt.Value * pixelWeight;
                            accumulatedWeights[yy, xx] += pixelWeight;
                        }
                    }
                }
            }

            // 计算加权平均值
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    if (accumulatedWeights[y, x] > 0)
                    {
                        _heatData[y, x] = accumulatedValues[y, x] / accumulatedWeights[y, x];
                        // 确保值在 [0, 1] 范围内
                        _heatData[y, x] = Math.Clamp(_heatData[y, x], 0.0, 1.0);
                    }
                    else
                    {
                        _heatData[y, x] = 0.0;
                    }
                }
            }
        }

        private WriteableBitmap UpdateHeatmapBitmap()
        {

            int stride = _width * 4;
            byte[] pixels = new byte[_height * stride];

            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    int dx = x - CircleCenterX;
                    int dy = y - CircleCenterY;
                    bool inside = dx * dx + dy * dy <= CircleRadius * CircleRadius;

                    double v = inside ? Math.Clamp(_heatData[y, x], 0.0, 1.0) : 0.0;
                    (byte r, byte g, byte b) = HeatValueToRgb(v);
                    int idx = y * stride + x * 4;
                    pixels[idx + 0] = b;
                    pixels[idx + 1] = g;
                    pixels[idx + 2] = r;
                    pixels[idx + 3] = inside && v > 0 ? (byte)255 : (byte)0; // 圆外透明
                }
            }

            var wb = new WriteableBitmap(_width, _height, 96, 96, PixelFormats.Bgra32, null);
            wb.WritePixels(new Int32Rect(0, 0, _width, _height), pixels, stride, 0);
            return wb;
        }

        private (byte r, byte g, byte b) HeatValueToRgb(double value)
        {
            // 确保值在 0~1 范围内，防止越界
            value = Math.Clamp(value, 0.0, 1.0);

            double r = 0, g = 0, b = 0;

            // 标准热力图色阶分段逻辑（线性渐变）
            if (value < 0.2)
            {
                // 深蓝 → 青色 (0.0: #00008B → 0.2: #00FFFF)
                b = 1.0;
                g = value / 0.2; // 0→1
                r = 0.0;
            }
            else if (value < 0.4)
            {
                // 青色 → 绿色 (0.2: #00FFFF → 0.4: #00FF00)
                g = 1.0;
                b = 1.0 - (value - 0.2) / 0.2; // 1→0
                r = 0.0;
            }
            else if (value < 0.6)
            {
                // 绿色 → 黄色 (0.4: #00FF00 → 0.6: #FFFF00)
                g = 1.0;
                r = (value - 0.4) / 0.2; // 0→1
                b = 0.0;
            }
            else if (value < 0.8)
            {
                // 黄色 → 橙色 (0.6: #FFFF00 → 0.8: #FFA500)
                r = 1.0;
                g = 1.0 - (value - 0.6) / 0.2; // 1→0.65（橙色的G值）
                b = 0.0;
            }
            else
            {
                // 橙色 → 亮红 (0.8: #FFA500 → 1.0: #FF0000)
                r = 1.0;
                g = 0.65 - (value - 0.8) / 0.2 * 0.65; // 0.65→0
                b = 0.0;
            }

            // 将 0~1 范围的颜色值转换为 0~255 的 byte 类型（四舍五入）
            byte R = (byte)Math.Round(r * 255);
            byte G = (byte)Math.Round(g * 255);
            byte B = (byte)Math.Round(b * 255);

            return (R, G, B);

            //value = Math.Clamp(value, 0.0, 1.0);
            //double hue = 240.0 - value * 240.0;
            //double s = 1.0, v = 1.0;

            //double c = v * s;
            //double hh = hue / 60.0;
            //double x = c * (1 - Math.Abs(hh % 2 - 1));
            //double m = v - c;

            //double rr = 0, gg = 0, bb = 0;
            //if (hh >= 0 && hh < 1) { rr = c; gg = x; bb = 0; }
            //else if (hh < 2) { rr = x; gg = c; bb = 0; }
            //else if (hh < 3) { rr = 0; gg = c; bb = x; }
            //else if (hh < 4) { rr = 0; gg = x; bb = c; }
            //else if (hh < 5) { rr = x; gg = 0; bb = c; }
            //else { rr = c; gg = 0; bb = x; }

            //byte R = (byte)Math.Round((rr + m) * 255);
            //byte G = (byte)Math.Round((gg + m) * 255);
            //byte B = (byte)Math.Round((bb + m) * 255);
            //return (R, G, B);
        }

        #endregion

        #region Circular insertion async

        /// <summary>
        /// 创建圆形区域
        /// </summary>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <param name="radius"></param>
        /// <param name="value"></param>
        /// <param name="weight"></param>
        public void CreateCircleRegion(Point point, double radius, double value, double weight = 1.0)
        {

            int delayMs = 100;
            _insertionCts = new CancellationTokenSource();
            var token = _insertionCts.Token;
            point = new Point(point.X / 2, point.Y / 2);
            Application.Current.Dispatcher.Invoke(() => InsertPoint(point, radius, value, weight));
            //await Task.Delay(delayMs, token);

        }

        /// <summary>
        /// 创建扇形区域
        /// </summary>
        /// <param name="fanRingList"></param>
        public void CreateSectorRegion(List<FanRing> fanRingList)
        {
            int delayMs = 100;
            _insertionCts = new CancellationTokenSource();
            var token = _insertionCts.Token;
            Application.Current.Dispatcher.Invoke(() =>
            {
                RenderAllFanRings(fanRingList);
                RenderHeatMap();
            });
            //await Task.Delay(delayMs, token);
        }

        public void ClearPoints()
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                _insertionCts?.Cancel();
                _insertionCts = null;
                _fanRingList.Clear();
                _points.Clear();
                Array.Clear(_heatData, 0, _heatData.Length);
                var wb = UpdateHeatmapBitmap();
                HeatmapBitmap = wb;
            });

        }

        #endregion

        #region 多扇环批量绘制与动态更新核心方法


        private readonly double _fanBaseHeatValue = 0.8; // 扇环基础热力值（0.0~1.0，对应橙红色）
        /// <summary>
        /// 批量绘制所有扇环（遍历扇环列表，渲染所有可见扇环）
        /// </summary>
        private void RenderAllFanRings(List<FanRing> fanRingList)
        {
            // 先清空热力图中原有扇环数据（保留点位数据，后续叠加）
            var tempHeatData = new double[_height, _width];
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    tempHeatData[y, x] = _heatData[y, x];
                }
            }
            Array.Clear(_heatData, 0, _heatData.Length);

            // 遍历所有扇环，逐个渲染
            foreach (var fanRing in fanRingList)
            {
                if (!fanRing.IsVisible) continue; // 跳过不可见扇环
                DrawSingleFanRing(fanRing);
            }

            // 叠加原有点位数据（保证点位不被扇环覆盖）
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    if (tempHeatData[y, x] > 0)
                    {
                        _heatData[y, x] = Math.Max(_heatData[y, x], tempHeatData[y, x]);
                    }
                }
            }
        }

        /// <summary>
        /// 绘制单个扇环（核心渲染逻辑，与原有扇环填充逻辑兼容）
        /// </summary>
        private void DrawSingleFanRing(FanRing fanRing)
        {
            // 转换角度为弧度
            double startRadian = fanRing.StartAngle * Math.PI / 180;
            double endRadian = fanRing.EndAngle * Math.PI / 180;

            // 构建扇环四个顶点
            List<FanVertex> vertices = new List<FanVertex>()
    {
        new FanVertex(
            fanRing.CenterX + fanRing.OuterRadius * Math.Cos(startRadian),
            fanRing.CenterY + fanRing.OuterRadius * Math.Sin(startRadian),
            fanRing.Vertex1Heat
        ),
        new FanVertex(
            fanRing.CenterX + fanRing.OuterRadius * Math.Cos(endRadian),
            fanRing.CenterY + fanRing.OuterRadius * Math.Sin(endRadian),
            fanRing.Vertex2Heat
        ),
        new FanVertex(
            fanRing.CenterX + fanRing.InnerRadius * Math.Cos(endRadian),
            fanRing.CenterY + fanRing.InnerRadius * Math.Sin(endRadian),
            fanRing.Vertex3Heat
        ),
        new FanVertex(
            fanRing.CenterX + fanRing.InnerRadius * Math.Cos(startRadian),
            fanRing.CenterY + fanRing.InnerRadius * Math.Sin(startRadian),
            fanRing.Vertex4Heat
        )
    };

            // 遍历像素，填充扇环区域
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    // 计算当前像素相对于扇环中心的距离和角度
                    double dx = x - fanRing.CenterX;
                    double dy = y - fanRing.CenterY;
                    double distance = Math.Sqrt(dx * dx + dy * dy);
                    double pixelAngle = Math.Atan2(dy, dx) * 180 / Math.PI;
                    if (pixelAngle < 0) pixelAngle += 360;

                    // 判断是否在当前扇环区域内
                    bool isInAngleRange = IsPixelInAngleRange(pixelAngle, fanRing.StartAngle, fanRing.EndAngle);
                    bool isInRadiusRange = distance >= fanRing.InnerRadius && distance <= fanRing.OuterRadius;
                    bool isInCircleMask = distance <= CircleRadius;

                    if (isInAngleRange && isInRadiusRange && isInCircleMask)
                    {
                        // 计算插值热力值并填充
                        double pixelHeat = CalculateFanPixelHeatValue(x, y, vertices);
                        _heatData[y, x] = Math.Max(_heatData[y, x], Math.Clamp(pixelHeat, 0.0, 1.0));
                    }
                }
            }
        }
        /// <summary>
        /// 反距离加权插值计算扇环内像素热力值
        /// </summary>
        private double CalculateFanPixelHeatValue(double x, double y, List<FanVertex> vertices)
        {
            double totalWeight = 0;
            double totalHeatValue = 0;

            foreach (var vertex in vertices)
            {
                // 计算像素到顶点的距离（避免除零）
                double distance = Math.Sqrt(Math.Pow(x - vertex.X, 2) + Math.Pow(y - vertex.Y, 2));
                double weight = distance < 1e-6 ? 1.0 : 1.0 / (distance * distance); // 反距离平方加权

                // 累加权重和热力值
                totalWeight += weight;
                totalHeatValue += vertex.HeatValue * weight;
            }

            // 返回加权平均热力值（无有效权重时返回基础值）
            return totalWeight > 0 ? totalHeatValue / totalWeight : _fanBaseHeatValue;
        }
        /// <summary>
        /// 判断像素角度是否在扇环角度范围内（支持跨0°/360°边界）
        /// </summary>
        private bool IsPixelInAngleRange(double pixelAngle, double startAngle, double endAngle)
        {
            // 处理正常范围（start < end，如135°-225°）
            if (startAngle < endAngle)
            {
                return pixelAngle >= startAngle && pixelAngle <= endAngle;
            }
            // 处理跨360°范围（start > end，如315°-45°）
            else
            {
                return pixelAngle >= startAngle || pixelAngle <= endAngle;
            }
        }

        /// <summary>
        /// 动态更新指定扇环的参数（修改后自动重新渲染）
        /// </summary>
        /// <param name="fanRingId">扇环唯一ID</param>
        /// <param name="newStartAngle">新起始角度（可选，传null不修改）</param>
        /// <param name="newEndAngle">新结束角度（可选，传null不修改）</param>
        /// <param name="newBaseHeatValue">新基础热力值（可选，传null不修改）</param>
        public void UpdateFanRingDynamically(int fanRingId, double? newStartAngle = null, double? newEndAngle = null, double? newBaseHeatValue = null)
        {
            // 查找指定ID的扇环
            var targetFan = _fanRingList.FirstOrDefault(f => f.Id == fanRingId);
            if (targetFan == null) return;

            // 更新参数（仅修改传入非null的参数）
            if (newStartAngle.HasValue) targetFan.StartAngle = newStartAngle.Value;
            if (newEndAngle.HasValue) targetFan.EndAngle = newEndAngle.Value;
            if (newBaseHeatValue.HasValue)
            {
                targetFan.BaseHeatValue = newBaseHeatValue.Value;
                // 同步更新顶点热力值（实现整体热力变化）
                targetFan.Vertex1Heat = newBaseHeatValue.Value + 0.1;
                targetFan.Vertex2Heat = newBaseHeatValue.Value;
                targetFan.Vertex3Heat = newBaseHeatValue.Value - 0.1;
                targetFan.Vertex4Heat = newBaseHeatValue.Value;
            }

            // 重新渲染所有扇环+刷新UI（核心：实现动态更新可视化）
            //RenderAllFanRings();
            UpdateHeatData(); // 叠加点位数据
            RenderHeatMap();
        }
        private void RenderHeatMap()
        {
            var wb = UpdateHeatmapBitmap();
            HeatmapBitmap = wb;

        }
        #endregion
    }

    public class HeatPoint
    {
        public double X { get; }
        public double Y { get; }
        public double Radius { get; }
        public double Value { get; }
        public double Weight { get; }

        public HeatPoint(double x, double y, double radius, double value)
        {
            X = x;
            Y = y;
            Radius = radius;
            Value = value;
            Weight = 1.0; // 默认权重
        }

        public HeatPoint(double x, double y, double radius, double value, double weight)
        {
            X = x;
            Y = y;
            Radius = radius;
            Value = value;
            Weight = weight;
        }
    }

    public class CirclePoint { public int Angle { get; set; } public int X { get; set; } public int Y { get; set; } }
    /// <summary>
    /// 独立扇环模型类（每个实例对应一个扇形/扇环区域，支持动态更新参数）
    /// </summary>
    public class FanRing
    {
        // 扇环唯一标识（用于动态更新时查找）
        public int Id { get; set; }

        // 位置与形状参数
        public double CenterX { get; set; }
        public double CenterY { get; set; }
        public double OuterRadius { get; set; }
        public double InnerRadius { get; set; }
        public double StartAngle { get; set; } // 起始角度（0°=右方，顺时针递增）
        public double EndAngle { get; set; }   // 结束角度

        // 热力值参数（支持渐变和基础值）
        public double BaseHeatValue { get; set; } // 基础热力值（0.0~1.0）
        public double Vertex1Heat { get; set; } // 外圆起始点热力
        public double Vertex2Heat { get; set; } // 外圆结束点热力
        public double Vertex3Heat { get; set; } // 内圆结束点热力
        public double Vertex4Heat { get; set; } // 内圆起始点热力

        // 可见性（是否渲染该扇环）
        public bool IsVisible { get; set; } = true;

        // 构造函数（初始化默认参数）
        public FanRing(int id, double centerX, double centerY, double outerRadius)
        {
            Id = id;
            CenterX = centerX;
            CenterY = centerY;
            OuterRadius = outerRadius;

            StartAngle = 0;
            EndAngle = 90;
            BaseHeatValue = 0.8;
            Vertex1Heat = 0.9;
            Vertex2Heat = 0.8;
            Vertex3Heat = 0.7;
            Vertex4Heat = 0.8;
            IsVisible = true;
        }
    }

    /// <summary>
    /// 扇环顶点模型（带独立热力值，实现渐变）
    /// </summary>
    public class FanVertex
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double HeatValue { get; set; }

        public FanVertex(double x, double y, double heatValue)
        {
            X = x;
            Y = y;
            HeatValue = Math.Clamp(heatValue, 0.0, 1.0);
        }
    }
}
