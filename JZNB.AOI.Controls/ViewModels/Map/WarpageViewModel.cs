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
        /// 是否圆环模式测量
        /// </summary>
        private bool isDotMeasure = true;

        private double min = 1200;
        private double max = 1210;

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
        }

        /// <summary>
        /// 更新圆环模式
        /// </summary>
        public void UpdateLoopMap()
        {
            warpageMapVM!.ClearCanvas();
            DrawConcentricCircles();
            UpdateMeasurePoints();
            AddMeasurePoint();
        }

        // 绘制同心圆
        private void DrawConcentricCircles()
        {
            // 绘制新的同心圆
            foreach (var loopParam in warpageMeasure!.MeasureLoop)
            {
                double radius = Math.Round(Math.Abs(loopParam.X - 189.415) * 2, 4);
                warpageMapVM!.DrawConcentricCircles(radius);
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
            if (isDotMeasure)
            {
                foreach (var point in warpageMapVM!.MeasurePoints)
                {
                    warpageMeasure!.MeasurePoint.Add(new WarpageMeasurePosition
                    {
                        Index = point.Index,
                        X = point.X,
                        Y = point.Y,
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
            isDotMeasure = nextAngle == 0 && outerRadius == 0 && innerRadius == 0;
            if (point.Index == 0)
            {
                standardValue = point.WarpageValue;
                Application.Current.Dispatcher.Invoke(() => { MeasureData!.Clear(); });

            }
            warpageMapVM!.UpdatePointColor(point.Index, true);

            double normalizeMeasureValue = NormalizeMeasureValue(point.WarpageValue);

            UpdateMeasureData(point);

            if (isDotMeasure)
            {
                heatMapVM!.CreateCircleRegion(point.ImagePoint, 5, normalizeMeasureValue);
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
            double lowerBound = (standardValue + warpageMeasure.AllowanceLowerLimit) - 2 * range;
            double upperBound = (standardValue + warpageMeasure!.AllowanceUpperLimit) + 2 * range;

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

            // 1. 预计算核心差值和各区间阈值，避免重复计算
            //double value = 0;
            //double range = warpageMeasure!.AllowanceUpperLimit - warpageMeasure.AllowanceLowerLimit;

            //double lowerLimit = standardValue + warpageMeasure.AllowanceLowerLimit;

            //double threshold1 = lowerLimit - 2 * range;  // 第一档阈值
            //double threshold2 = lowerLimit - 1 * range;  // 第二档阈值
            //double threshold3 = lowerLimit + 0 * range;  // 第三档阈值
            //double threshold4 = lowerLimit + 1 * range;  // 第四档阈值
            //double threshold5 = lowerLimit + 2 * range;  // 第五档阈值

            //// 2. 简化的区间判断（直接、无冗余）
            //if (realityMeasureValue < threshold1)
            //{
            //    value = 0.1;
            //}
            //else if (realityMeasureValue < threshold2)
            //{
            //    value = 0.2;
            //}
            //else if (realityMeasureValue < threshold3)
            //{
            //    value = 0.4;
            //}
            //else if (realityMeasureValue < threshold4)
            //{
            //    value = 0.5;
            //}
            //else if (realityMeasureValue < threshold5)
            //{
            //    value = 0.7;
            //}
            //else if (realityMeasureValue < double.PositiveInfinity)
            //{
            //    value = 0.9;
            //}
            //else
            //{
            //    value = 1.0;
            //}
            //return value;
        }
    }
}
