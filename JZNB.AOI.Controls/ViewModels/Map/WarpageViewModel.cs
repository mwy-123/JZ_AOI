using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.Map.Warpage;
using JZNB.AOI.Globals;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Identity.Client;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Controls.ViewModels.Map
{
    public partial class WarpageViewModel : ViewModelBase
    {
        HeatMapViewModel? heatMapVM;
        WarpageMapViewModel? warpageMapVM;
        MeasureRecipe? measureRecipe;
        WarpageMeasure? warpageMeasure;
        WarpageMeasureEvent? warpageModel;

        /// <summary>
        /// 标准测量值
        /// </summary>
        private double standardValue = 0;

        /// <summary>
        /// 是否点模式测量
        /// </summary>
        private bool isDotMeasure = true;

        /// <summary>
        /// warpage值
        /// </summary>
        private List<double> planesWar = new List<double>();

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
        public WarpageViewModel()
        {
            this.heatMapVM = NavService.Services!.GetKeyedService<HeatMapViewModel>("Warpage");
            this.warpageMapVM = NavService.Services!.GetRequiredService<WarpageMapViewModel>();

            warpageModel = NavService.Services!.GetRequiredService<WarpageMeasureEvent>();
            warpageModel.OnNoticeUpdateMap += NoticeUpdateMap;
            warpageModel.OnUpdateLoopMap += UpdateLoopMap;
            warpageModel.OnClearAllCanvas += ClearAllCanver;
            warpageModel.OnUpdateDotMap += UpdateDotMap;
        }

        public void LoadRecipe(MeasureRecipe recipe)
        {
            this.measureRecipe = recipe;

            double d = GlobalData.RotationCenterCaliResult.CenterX;
            warpageMapVM!.waferMatPath = Path.Combine(recipe.RecipeAttachmentPath, recipe.WaferMapInfo!.Name, recipe.WaferMapInfo.WaferMatSaveName);
            warpageMeasure = recipe.WarpageMeasure;
            string mapPath = Path.Combine(recipe.RecipeAttachmentPath, recipe.WaferMapInfo.Name, recipe.WaferMapInfo.WaferImageSaveName);
            warpageMapVM!.LoadMapImage(mapPath);
            isDotMeasure = !warpageMeasure.IsLoopMeasure;
        }

        /// <summary>
        /// 更新圆环模式
        /// </summary>
        public void UpdateLoopMap()
        {
            planesWar.Clear();

            warpageMapVM!.ClearCanvas();
            DrawLine();
            //DrawConcentricCircles();
            //UpdateMeasurePoints();
            //AddMeasurePoint();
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
                double x = Math.Round(300 + (rowParam.X - 186.7458) * (600/306.1453), 4);
                warpageMapVM!.DrawLine(x);
                for (int i = 0; i < 600 / rowParam.Y; i++)
                {
                    MeasurePointViewModel point = new MeasurePointViewModel
                    {
                        Index = pointId++,
                        Name = $"P_{pointId}",
                        X = x - 2.5,
                        Y = (i ) * rowParam.X - 2.5,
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

                for (int i = 0; i < count; i++)
                {
                    double angle = loopParam.Angle * (i + 1);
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


        public void CreateCircleRegion(Point point, double radius, double value, double weight = 1.0)
        {
            heatMapVM!.CreateCircleRegion(point, radius, value, weight);
        }
        public void CreateSectorRegion(List<FanRing> fanRingList)
        {
            heatMapVM!.CreateSectorRegion(fanRingList);
        }
        public void ClearAllCanver()
        {
            heatMapVM!.ClearPoints();
            warpageMapVM!.ClearCanvas();
        }

        private void NoticeUpdateMap(WarpageMeasurePosition point, double curAngle, double nextAngle, double outerRadius, double innerRadius)
        {
            //isDotMeasure = nextAngle == 0 && outerRadius == 0 && innerRadius == 0;
            if (point.Index == 0)
            {
                standardValue = point.WarpageValue;
                Application.Current.Dispatcher.Invoke(() => { MeasureData!.Clear(); });
            }

            warpageMapVM!.UpdatePointColor(point.Index, true);
            planesWar.Add(point.WarpageValue);

            double normalizeMeasureValue = NormalizeMeasureValue(point.WarpageValue);
            warpageMapVM!.MeasurePoints.FirstOrDefault(p => p.Index == point.Index)!.WarpageValue = point.WarpageValue;

            UpdateMeasureData(point);

            if (!warpageMeasure!.IsLoopMeasure)
            {
                heatMapVM!.CreateCircleRegion(point.ImagePoint, 20, normalizeMeasureValue);
            }
            else
            {

                outerRadius = Math.Abs(outerRadius - 189.415) * 2;
                innerRadius = innerRadius == 0 ? 0 : Math.Abs(innerRadius - 189.415) * 2;
                var fan2 = new FanRing(point.Index, 150, 150, outerRadius / 2)
                {
                    StartAngle = curAngle,
                    EndAngle = nextAngle,
                    InnerRadius = innerRadius / 2,
                    BaseHeatValue = normalizeMeasureValue,
                    Vertex1Heat = normalizeMeasureValue,
                    Vertex2Heat = normalizeMeasureValue,
                    Vertex3Heat = normalizeMeasureValue,
                    Vertex4Heat = normalizeMeasureValue
                };
                List<FanRing> fanRings = new List<FanRing>();
                fanRings.Add(fan2);
                heatMapVM!.CreateSectorRegion(fanRings);
            }
        }

        private void UpdateDotMap()
        {
            heatMapVM!.ClearPoints();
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
    }
}
