using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Dm;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.HeatMap;
using JZNB.AOI.Controls.Views.HeatMap;
using JZNB.AOI.Controls.Views.Map.Warpage;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Motion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Client;
using Newtonsoft.Json.Linq;
using OxyPlot;
using ScottPlot.Plottables;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using static JZNB.AOI.Algo.WarpageCal;

namespace JZNB.AOI.Controls.ViewModels.Map
{
    public partial class WarpageViewModel : ViewModelBase
    {
        string ModuleName = "WarpageViewModel";
        HeatMapViewModel? heatMapVM;
        WarpageMapViewModel? warpageMapVM;
        TTVMapViewModel? ttvMapVM;

        MeasureRecipe? measureRecipe;
        WarpageMeasure? warpageMeasure;

        //  单例 HeatMapUC 实例（整个应用唯一）
        private  HeatMapUC _heatMapUCSingleton;

        private UIElement heatMapUC;

        public UIElement HeatMapUC
        {
            get { return heatMapUC; }
            set { heatMapUC = value; }
        }



        private const double MechanicalCenterX = 186.7458; // 机械坐标圆心X
        private const double ImageCenterX = 300;           // 图像坐标圆心X
        private const double MechanicalDiameter = 306;     // 机械直径
        private const double ImageDiameter = 600;          // 图像直径

        /// <summary>
        /// 标准测量值
        /// </summary>
        private double standardValue = 0;

        /// <summary>
        /// 是否点模式测量
        /// </summary>
        private bool isDotMeasure = true;

        /// <summary>
        /// 测量数据
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<WarpageMeasurePosition>? measureData = new();

        private bool _isAllowClick;
        /// <summary>
        /// 是否允许点击
        /// </summary>
        public bool IsAllowClick
        {
            get => _isAllowClick;
            set { _isAllowClick = value; OnPropertyChanged(); warpageMapVM!.IsAllowClick = value; }
        }

        public WarpageViewModel(IMessenger messenger)
        {
            _heatMapUCSingleton = NavService.Services!.GetRequiredKeyedService<HeatMapUC>("Warpage");
            this.heatMapVM = NavService.Services!.GetRequiredKeyedService<HeatMapViewModel>("Warpage");
            _heatMapUCSingleton.DataContext = this.heatMapVM;
            HeatMapUC = _heatMapUCSingleton;

            this.warpageMapVM = NavService.Services!.GetRequiredService<WarpageMapViewModel>();
            this.ttvMapVM= NavService.Services!.GetRequiredKeyedService<TTVMapViewModel>("Warpage");

            messenger.Register<UpdateDotMapMessage>(this, (recipient, message) => UpdateDotMap(message.Value));
            messenger.Register<UpdateHeatMapMessage>(this, (recipient, message) => UpdateHeatMap(message.Value));
            messenger.Register<UpdateWaferMapMessage>(this, (recipient, message) => UpdateWaferMap(message.Value));
            messenger.Register<ClearAllCanvasMessage>(this, (recipient, message) => ClearAllCanver());
        }

        public void LoadRecipe(MeasureRecipe recipe, string ucName)
        {
            //this.heatMapVM = NavService.Services!.GetKeyedService<HeatMapViewModel>(ucName);

            warpageMapVM!.waferMatPath = Path.Combine(recipe.RecipeAttachmentPath, recipe.WaferMapInfo!.Name, recipe.WaferMapInfo.WaferMatSaveName);
            string mapPath = Path.Combine(recipe.RecipeAttachmentPath, recipe.WaferMapInfo.Name, recipe.WaferMapInfo.WaferImageSaveName);
            warpageMapVM!.LoadMapImage(mapPath);

        }

        /// <summary>
        /// 更新Wafer Map
        /// </summary>
        public void UpdateWaferMap(MeasureRecipe recipe)
        {

            this.measureRecipe = recipe;

            warpageMeasure = recipe.WarpageMeasure;

            if (warpageMeasure!.IsLoopMeasure)
            {
                ClearAllCanver();
                DrawConcentricCircles();
                UpdateMeasurePoints();
                AddMeasurePoint();
            }
            else if (warpageMeasure.IsLineMeasure)
            {

            }
            else
            {
                //ClearAllCanver();
                UpdateDotMap();
                AddMeasurePoint();
            }


        }
        /// <summary>
        /// 更新垂直模式
        /// </summary>
        public void UpdateRowMap()
        {
            warpageMapVM!.ClearCanvas();
            DrawLine();
        }

        /// <summary>
        /// 绘制同心圆
        /// </summary>
        private void DrawConcentricCircles()
        {
            // 绘制新的同心圆
            foreach (var loopParam in warpageMeasure!.MeasureLoop)
            {
                double radius = Math.Round(Math.Abs(loopParam.X - 189.415) * 2, 4);
                warpageMapVM!.DrawConcentricCircles(radius);
                ttvMapVM!.DrawConcentricCircles(radius);
            }
        }

        /// <summary>
        /// 计算比例系数
        /// </summary>
        private double GetScaleRatio()
        {
            // 避免除零异常
            if (ImageDiameter == 0)
            {
                LogService.Warn($"图像直径不能为0", ModuleName);
                return 1.0; // 返回默认比例
            }
            return MechanicalDiameter / ImageDiameter;
        }

        /// <summary>
        /// 机械X坐标转换为图像X坐标
        /// </summary>
        /// <param name="mechanicalX">机械X坐标值</param>
        /// <returns>对应的图像X坐标值</returns>
        public double MechanicalToImageX(double mechanicalX)
        {
            try
            {
                double scaleRatio = GetScaleRatio();
                // 1. 计算机械坐标相对圆心的偏移
                double deltaMechanical = mechanicalX - MechanicalCenterX;
                // 2. 换算为图像坐标偏移
                double deltaImage = deltaMechanical / scaleRatio;
                // 3. 计算最终图像坐标
                double imageX = ImageCenterX + deltaImage;

                return Math.Round(imageX, 4); // 保留4位小数
            }
            catch (Exception ex)
            {
                LogService.Warn($"计算坐标转换时发生异常: {ex.Message}", ModuleName);
                return 0.0; // 出现异常时返回默认值
            }
        }

        /// <summary>
        /// 绘制水平线
        /// </summary>
        private void DrawLine()
        {

            int pointId = 0;
            foreach (var rowParam in warpageMeasure!.MeasureRow)
            {
                double x = MechanicalToImageX(rowParam.X);
                warpageMapVM!.DrawLine(x);
                for (int i = 0; i < 600 / rowParam.Y; i++)
                {
                    MeasurePointViewModel point = new MeasurePointViewModel
                    {
                        Index = pointId++,
                        Name = $"P_{pointId}",
                        X = x - 2.5,
                        Y = (i) * rowParam.X - 2.5,
                        //StagePoint = position,
                        //Angle = angle,
                        //Radius = radius,
                        IsMeasured = false,
                        ZIndex = 30
                    };
                    warpageMapVM!.UpdateMeasurePoints(point);
                }
            }

        }

        // 更新测量点
        private void UpdateMeasurePoints()
        {
            int pointId = 0;
            warpageMapVM!.MeasurePoints.Clear();
            foreach (var loopParam in warpageMeasure!.MeasureLoop)
            {
                double radius = Math.Round(Math.Abs(loopParam.X - 189.415) * 2, 4);
                int count = loopParam.Count;
                ttvMapVM!.DrawCircleDot(radius, loopParam.Angle);
                for (int i = 0; i < count; i++)
                {
                    double angle = loopParam.Angle * i ;
                    double radians = angle * Math.PI / 180;

                    // 计算点坐标
                    double x = Math.Round(300 + radius * Math.Cos(radians), 4);
                    double y = Math.Round(300 + radius * Math.Sin(radians), 4);
                    Position2D position = new Position2D(x, y);
                    // 创建点
                    MeasurePointViewModel point = new MeasurePointViewModel
                    {
                        Index = pointId++,
                        Name = $"P_{pointId}",
                        X = x,
                        Y = y,
                        StagePoint = position,
                        Angle = angle,
                        Radius = radius,
                        IsMeasured = false,
                        ZIndex = 30
                    };
                    warpageMapVM!.UpdateMeasurePoints(point);
                    
                }
            }

        }

        // 更新点颜色
        public void UpdatePointColor(int pointIndex, bool isMeasured)
        {
            warpageMapVM!.UpdatePointColor(pointIndex, isMeasured);
            ttvMapVM!.UpdateDot(pointIndex, isMeasured,0.0);

        }

        public void AddMeasurePoint()
        {
            warpageMeasure!.MeasurePoint.Clear();
            if (!warpageMeasure.IsLoopMeasure)
            {
                foreach (var point in warpageMapVM!.MeasurePoints)
                {
                    warpageMeasure!.MeasurePoint.Add(new WarpageMeasurePosition
                    {
                        Index = point.Index,
                        X = point.StagePoint.X,
                        Y = point.StagePoint.Y,
                        R = -90,
                        ImagePoint = point.ImagePoint
                    });
                }
            }
            else
            {
                foreach (var point in warpageMapVM!.MeasurePoints)
                {
                    warpageMeasure!.MeasurePoint.Add(new WarpageMeasurePosition
                    {
                        Index = point.Index,
                        X = point.Radius,
                        Y = 189.415,
                        R = point.Angle,
                        ImagePoint = point.ImagePoint
                    });
                }
            }
        }
        public void ClearAllCanver()
        {
            //heatMapVM!.ClearPoints();
            warpageMapVM!.ClearCanvas();
            ttvMapVM!.ClearAllShapes();
            heatMapVM!.ClearHeatmap();
        }

        /// <summary>
        /// 更新点测量数据和颜色
        /// </summary>
        /// <param name="point"></param>
        private void UpdateDotMap(WarpageMeasurePosition point)
        {
            if (point.Index == 0)
            {
                standardValue = point.WarpageValue;
                Application.Current.Dispatcher.Invoke(() => { MeasureData!.Clear(); });
            }

            warpageMapVM!.UpdatePointColor(point.Index, true);
            ttvMapVM!.UpdateDot(point.Index, true, point.WarpageValue);

            warpageMapVM!.MeasurePoints.FirstOrDefault(p => p.Index == point.Index)!.WarpageValue = point.WarpageValue;
            UpdateMeasureData(point);

        }

        /// <summary>
        /// 更新热力图
        /// </summary>
        private void UpdateHeatMap(List<HeatPoint> heatPoint)
        {
            ObservableCollection<HeatPoint> controlPoints = new ObservableCollection<HeatPoint>();
            foreach (var item in heatPoint)
            {
                controlPoints.Add(item);
            }
            heatMapVM!.GenerateCircleHeatmap(controlPoints);
           
            for (int i = 0; i < MeasureData!.Count; i++)
            {
                MeasureData[i].AlgValue= heatPoint[i].AlgValue;
            }
            
        }

        ///// <summary>
        ///// 更新扇形区域热力图
        ///// </summary>
        ///// <param name="data"></param>
        //private void UpdateSectorHeatMap(List<HeatPoint> heatPoint)
        //{

        //    ObservableCollection<HeatPoint> controlPoints = new ObservableCollection<HeatPoint>();
        //    foreach (var item in heatPoint)
        //    {
        //        controlPoints.Add(item);
        //    }
        //    //Random random = new Random();
        //    //for (int i = 0; i < warpageMeasure!.MeasureLoop.Count; i++)
        //    //{
        //    //    WarpageLoopParam curLoopParam = warpageMeasure!.MeasureLoop[i];

        //    //    double radius = Math.Abs(warpageMeasure!.MeasureLoop[i].X - 189.415);
        //    //    for (int j = 0; j < curLoopParam.Count; j++)
        //    //    {
        //    //        double angle = curLoopParam.Angle * j;

        //    //        double x = radius * Math.Cos(angle);
        //    //        double y = radius * Math.Sin(angle);
        //    //        // 生成随机值
        //    //        double value = new Random().NextDouble();

        //    //        controlPoints.Add(new HeatPoint { X = x, Y = y, Value = value });
        //    //    }
        //    //}
        //    heatMapVM1!.GenerateCircleHeatmap(controlPoints);

        //    return;

        //    //for (int i = 0; i < 30; i++)
        //    //{
        //    //    // 在圆形区域内生成随机点
        //    //    double angle = 12 * i; /*random.NextDouble() * 2 * Math.PI*/;
        //    //    double r = 150; /*Radius * Math.Sqrt(random.NextDouble());*/ // 均匀分布

        //    //    double x = r * Math.Cos(angle);
        //    //    double y = r * Math.Sin(angle);

        //    //    // 生成随机值
        //    //    double value = random.NextDouble();

        //    //    controlPoints.Add(new ControlPoint { X = x, Y = y, Value = value });
        //    //}
        //    //for (int i = 0; i < 30; i++)
        //    //{
        //    //    // 在圆形区域内生成随机点
        //    //    double angle = 12 * i; /*random.NextDouble() * 2 * Math.PI*/;
        //    //    double r = 120; /*Radius * Math.Sqrt(random.NextDouble());*/ // 均匀分布

        //    //    double x = r * Math.Cos(angle);
        //    //    double y = r * Math.Sin(angle);

        //    //    // 生成随机值
        //    //    double value = random.NextDouble();

        //    //    controlPoints.Add(new ControlPoint { X = x, Y = y, Value = value });
        //    //}
        //    //for (int i = 0; i < 30; i++)
        //    //{
        //    //    // 在圆形区域内生成随机点
        //    //    double angle = 12 * i; /*random.NextDouble() * 2 * Math.PI*/;
        //    //    double r = 100; /*Radius * Math.Sqrt(random.NextDouble());*/ // 均匀分布

        //    //    double x = r * Math.Cos(angle);
        //    //    double y = r * Math.Sin(angle);

        //    //    // 生成随机值
        //    //    double value = random.NextDouble();

        //    //    controlPoints.Add(new ControlPoint { X = x, Y = y, Value = value });
        //    //}
        //    //for (int i = 0; i < 30; i++)
        //    //{
        //    //    // 在圆形区域内生成随机点
        //    //    double angle = 12 * i; /*random.NextDouble() * 2 * Math.PI*/;
        //    //    double r = 80; /*Radius * Math.Sqrt(random.NextDouble());*/ // 均匀分布

        //    //    double x = r * Math.Cos(angle);
        //    //    double y = r * Math.Sin(angle);

        //    //    // 生成随机值
        //    //    double value = random.NextDouble();

        //    //    controlPoints.Add(new ControlPoint { X = x, Y = y, Value = value });
        //    //}




        //    int pointIndex = 0;
        //    int valueIndex = 0;
        //    List<FanRing> fanRings = new List<FanRing>();
        //    for (int i = 0; i < warpageMeasure!.MeasureLoop.Count; i++)
        //    {
        //        WarpageLoopParam curLoopParam = warpageMeasure!.MeasureLoop[i];
        //        double innerRadius = i == warpageMeasure!.MeasureLoop.Count - 1 ? 0 : warpageMeasure!.MeasureLoop[i + 1].X;
        //        innerRadius = innerRadius == 0 ? 0 : Math.Abs(innerRadius - 189.415) * 2;
        //        int count = curLoopParam.Count;

        //        int startPointIndex = pointIndex;// 计算当前圈的起始索引
        //        bool isClockwise = i % 2 == 0; // 偶数圈顺时针

        //        double firstAngle = 0;

        //        // 遍历当前圈的所有点
        //        for (int j = 0; j < count; j++)
        //        {
        //            int actualIndex;  // 根据方向计算实际点索引

        //            if (isClockwise)
        //            {
        //                // 顺时针：从起始点开始正向遍历
        //                actualIndex = startPointIndex + j;
        //            }
        //            else
        //            {
        //                // 逆时针：从起始点开始反向遍历
        //                actualIndex = startPointIndex + count - j - 1;
        //            }

        //            WarpageMeasurePosition point = warpageMeasure.MeasurePoint[actualIndex];

        //            // 计算目标角度
        //            double targetAngle = point.R;

        //            // 记录第一个点的角度
        //            if (j == 0)
        //                firstAngle = targetAngle;

        //            // 计算下一个角度
        //            double startAngle = 0;
        //            double endAngle = 0;

        //            // 计算下一个点的索引
        //            int nextIndex;
        //            if (isClockwise)
        //            {
        //                startAngle = point.R;
        //                nextIndex = startPointIndex + j + 1;
        //                endAngle = j == count - 1 ? firstAngle : warpageMeasure.MeasurePoint[nextIndex].R;
        //            }
        //            else
        //            {
        //                endAngle = point.R;
        //                nextIndex = startPointIndex + count - j - 1 - 1;
        //                startAngle = j == count - 1 ? firstAngle : warpageMeasure.MeasurePoint[nextIndex].R;
        //            }

        //            Color color = JudgmentInterval(heatPoint[valueIndex++].Value);

        //            if (warpageMeasure!.IsRandomMeasure)
        //            {
        //                heatMapVM!.CreateCircleRegion(point.ImagePoint, 20, 0);
        //            }
        //            else
        //            {
        //                double outerRadius = i == 0 ? 300 : Math.Abs(curLoopParam.X - 189.415) * 2;

        //                var fan2 = new FanRing(point.Index, 150, 150, outerRadius / 2)
        //                {
        //                    StartAngle = startAngle,
        //                    EndAngle = endAngle,
        //                    InnerRadius = innerRadius / 2,
        //                    Color = color,
        //                };
        //                fanRings.Add(fan2);
        //            }
        //        }
        //        // 更新 pointIndex，为下一圈做准备
        //        pointIndex += count;
        //    }
        //    heatMapVM!.CreateSectorRegion(fanRings);
        //}
        ///// <summary>
        ///// 更新矩形热力图
        ///// </summary>
        ///// <param name="data"></param>
        //private void UpdateRectangleHeatMap(List<HeatPoint> heatPoint)
        //{

        //}
        ///// <summary>
        ///// 更新圆形热力图
        ///// </summary>
        ///// <param name="data"></param>
        //private void UpdateCircleHeatMap(List<HeatPoint> heatPoint)
        //{

        //}



        private void UpdateDotMap()
        {
            //heatMapVM!.ClearPoints();
            for (int i = 0; i < warpageMapVM!.MeasurePoints.Count; i++)
            {
                warpageMapVM!.UpdatePointColor(i, false);
            }
            AddMeasurePoint();
        }

        private void UpdateMeasureData(WarpageMeasurePosition point)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (MeasureData != null)
                {
                    MeasureData.Add(new WarpageMeasurePosition() { Index = MeasureData.Count, X = point.X, Y = point.Y, R = point.R, WarpageValue = point.WarpageValue });

                }
            });
        }


        private double NormalizeMeasureValue(double realityMeasureValue)
        {
            // 防止max和min相等导致除零错误
            if (Math.Abs(warpageMeasure!.AllowanceUpperLimit - warpageMeasure.AllowanceLowerLimit) < double.Epsilon)
            {
                return 0.5; // 区间无差异时返回中间值
            }

            double range = warpageMeasure!.AllowanceUpperLimit - warpageMeasure.AllowanceLowerLimit;
            // 计算2倍区间的上下边界
            double lowerBound = (1200 + warpageMeasure.AllowanceLowerLimit) - 2 * range;
            double upperBound = (1200 + warpageMeasure!.AllowanceUpperLimit) + 2 * range;

            // 1. 超出下边界：归一化到0
            if (realityMeasureValue <= lowerBound)
            {
                return 0.1;
            }
            // 2. 超出上边界：归一化到1
            else if (realityMeasureValue >= upperBound)
            {
                return 1.0;
            }
            // 3. 区间内：线性归一化到[0,1]
            else
            {
                // Min-Max归一化核心公式：(值 - 最小值) / (最大值 - 最小值)
                // 这里调整为基于2倍区间的边界，让值映射到[0,1]
                return (realityMeasureValue - lowerBound) / (upperBound - lowerBound);
            }
        }

        /// <summary>
        /// 判断区间并返回对应颜色
        /// </summary>
        /// <param name="value">算法计算值</param>
        /// <returns></returns>
        private Color JudgmentInterval(double value)
        {
            foreach (AllowanceTable data in warpageMeasure!.AllowanceTables)
            {
                if (value > data.LowerLimit && value <= data.UpperLimit)
                {
                    return data.SelectedColor;
                }

            }
            return Colors.Green; // 默认颜色
        }

    }
}
