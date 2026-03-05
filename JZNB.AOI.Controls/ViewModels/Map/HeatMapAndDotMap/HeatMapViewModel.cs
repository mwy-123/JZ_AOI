using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.WarpageAndTTV;
using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using OxyPlot.Wpf;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Controls.ViewModels.Map.HeatMapAndDotMap
{
    public partial class HeatMapViewModel : ViewModelBase
    {

        [ObservableProperty]
        private PlotModel? plotModel;

        [ObservableProperty]
        private int gridSize = 100;

        [ObservableProperty]
        private double centerX = 0;  // 圆心X坐标 (-150到150)

        [ObservableProperty]
        private double centerY = 0;  // 圆心Y坐标 (-150到150)

        [ObservableProperty]
        private double radius = 150;  // 圆半径

        [ObservableProperty]
        private bool showBorder = true;

        [ObservableProperty]
        private double minValue = 0;

        [ObservableProperty]
        private double maxValue = 1;

        [ObservableProperty]
        private int randomPointCount = 200;  // 随机点的数量

        [ObservableProperty]
        private double smoothFactor = 0.1;   // 平滑因子
        [ObservableProperty]
        private double minCoordinate = -150;  // 最小坐标

        [ObservableProperty]
        private double maxCoordinate = 150;   // 最大坐标

        ObservableCollection<HeatPointInfo> heatPoints = new ObservableCollection<HeatPointInfo>();

        public void CreateNewPlotModel()
        {
            if (PlotModel == null)
            {
                return;
            }

            // GenerateCircleHeatmap(heatPoints);


            // 2. 清理 PlotModel 内部资源（避免内存泄漏）
            //if (plotModel != null)
            //{
            //    // 清空所有系列（释放数据引用）
            //    plotModel.Series.Clear();
            //    // 清空坐标轴（如有）
            //    plotModel.Axes.Clear();

            //}

        }

        /// <summary>
        /// 生成圆形热力图
        /// </summary>
        public void GenerateCircleHeatmap(ObservableCollection<HeatPointInfo> controlPoints)
        {
            heatPoints = controlPoints;
            var model = new PlotModel
            {
                //Title = "圆形热力图",
                Background = OxyColors.White,
                PlotType = PlotType.Cartesian
            };

            // 创建数据网格
            var data = new double[GridSize, GridSize];

            // 使用径向基函数插值
            data = InterpolateWithRBF(controlPoints, GridSize);


            // 创建热力图系列
            var heatMapSeries = new HeatMapSeries
            {
                X0 = MinCoordinate,
                X1 = MaxCoordinate,
                Y0 = MinCoordinate,
                Y1 = MaxCoordinate,
                Interpolate = true,
                Data = data,
                LabelFontSize = 0,
                RenderMethod = HeatMapRenderMethod.Bitmap,
                TrackerFormatString = "值: {6:0.00}"
            };

            model.Series.Add(heatMapSeries);

            // 添加圆形边界线
            if (ShowBorder)
            {
                //var circlePoints = new Point[100];
                //for (int k = 0; k < 100; k++)
                //{
                //    double angle = 2 * Math.PI * k / 99;
                //    circlePoints[k] = new Point(
                //        CenterX + Radius * Math.Cos(angle),
                //        CenterY + Radius * Math.Sin(angle)
                //    );
                //}

                var circleSeries = new LineSeries
                {
                    Title = "圆形边界",
                    Color = OxyColors.Black,
                    LineStyle = LineStyle.Solid,
                    StrokeThickness = 1
                };

                //foreach (var point in circlePoints)
                //{
                //    circleSeries.Points.Add(new DataPoint(point.X, point.Y));
                //}

                model.Series.Add(circleSeries);
            }

            // 添加坐标轴
            var xAxis = new LinearAxis
            {
                Position = AxisPosition.Bottom,
                Title = "X",
                Minimum = MinCoordinate,
                Maximum = MaxCoordinate,
                MajorStep = 50,
                MinorStep = 10,
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColors.LightGray,
                MinorGridlineStyle = LineStyle.Dot,
                MinorGridlineColor = OxyColors.LightGray
            };

            var yAxis = new LinearAxis
            {
                Position = AxisPosition.Left,
                Title = "Y",
                Minimum = MinCoordinate,
                Maximum = MaxCoordinate,
                MajorStep = 50,
                MinorStep = 10,
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColors.LightGray,
                MinorGridlineStyle = LineStyle.Dot,
                MinorGridlineColor = OxyColors.LightGray
            };

            model.Axes.Add(xAxis);
            model.Axes.Add(yAxis);

            // 添加颜色轴
            model.Axes.Add(new LinearColorAxis
            {
                Position = AxisPosition.Top,
                Title = "强度",
                Palette = OxyPalettes.Jet(100),
                Minimum = MinValue,
                Maximum = MaxValue
            });

            PlotModel = model;
        }

        // 将网格索引映射到实际坐标
        private double MapIndexToCoordinate(int index, int size, double min, double max)
        {
            return min + (max - min) * index / (size - 1);
        }

        // 使用径向基函数插值
        private double[,] InterpolateWithRBF(ObservableCollection<HeatPointInfo> controlPoints, int size)
        {
            var result = new double[size, size];

            for (int i = 0; i < size; i++)
            {
                for (int j = 0; j < size; j++)
                {
                    double x = MapIndexToCoordinate(i, size, MinCoordinate, MaxCoordinate);
                    double y = MapIndexToCoordinate(j, size, MinCoordinate, MaxCoordinate);

                    double dx = x - CenterX;
                    double dy = y - CenterY;
                    double distanceToCenter = Math.Sqrt(dx * dx + dy * dy);

                    if (distanceToCenter <= Radius)
                    {
                        result[i, j] = RBFInterpolate(x, y, controlPoints);
                    }
                    else
                    {
                        result[i, j] = double.NaN;
                    }
                }
            }
            return result;
        }

        /// <summary>
        /// 径向基函数插值（用于平滑过渡）
        /// </summary>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <param name="points"></param>
        /// <returns></returns>
        private double RBFInterpolate(double x, double y, ObservableCollection<HeatPointInfo> points)
        {
            double sumWeight = 0;
            double sumValue = 0;

            // 高斯径向基函数
            foreach (var point in points)
            {
                double dist = Math.Sqrt(Math.Pow(x - point.X, 2) + Math.Pow(y - point.Y, 2));

                // 使用高斯函数作为权重
                double sigma = 30 * 0.4; // 调整sigma以适应新的坐标范围
                double weight = Math.Exp(-dist * dist / (2 * sigma * sigma));

                sumWeight += weight;
                sumValue += weight * point.Value;
            }

            if (sumWeight > 0)
            {
                return sumValue / sumWeight;
            }

            return 0;
        }

        /// <summary>
        /// 清除热力图数据，重置 PlotModel
        /// </summary>
        public void ClearHeatmap()
        {
            PlotModel = new PlotModel();
        }
    }
}
