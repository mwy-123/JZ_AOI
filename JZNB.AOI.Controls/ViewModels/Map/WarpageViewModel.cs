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
        /// 归一化测量值
        /// </summary>
        private double normalizeMeasureValue = 0;

        /// <summary>
        /// 标准测量值
        /// </summary>
        private double standardValue = 0;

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
            foreach (var point in warpageMapVM!.MeasurePoints)
            {
                warpageMeasure!.MeasurePoint.Add(new WarpageMeasurePosition
                {
                    Index = point.Index,
                    R = point.Angle,
                    ImagePoint = point.ImagePoint,
                    StagePoint = point.StagePoint
                });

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
            if (point.Index == 0)
            {
                standardValue = point.WarpageValue;
                Application.Current.Dispatcher.Invoke(() => {MeasureData!.Clear(); });
                
            }
                

            warpageMapVM!.UpdatePointColor(point.Index, true);

            // NormalizeMeasureValue(point.WarpageValue);
            normalizeMeasureValue=new Random().NextDouble();
            UpdateMeasureData(point.StagePoint, point.WarpageValue);

            if (nextAngle == 0 && outerRadius == 0 && innerRadius == 0)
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

        private void UpdateMeasureData(Position2D position2D, double WarpageValue)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (MeasureData != null)
                {
                    MeasureData.Add(new WarpageMeasurePosition() { Index = MeasureData.Count, X = position2D.X, Y = position2D.Y, WarpageValue = WarpageValue });

                }
            });

        }
        private void NormalizeMeasureValue(double realityMeasureValue)
        {
            double differentialValue = realityMeasureValue - standardValue;

            if (true)
            {
                
            }

            normalizeMeasureValue = 0;
        }

    }
}
