using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using Dm;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Map.HeatMapAndDotMap;
using JZNB.AOI.Controls.Views.Map.HeatMapAndDotMap;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.WarpageAndTTV;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Motion;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Windows;
using System.Windows.Media;
using static JZNB.AOI.Algo.WarpageCal;

namespace JZNB.AOI.Controls.ViewModels.Warpage
{
    public partial class WarpageViewModel : ViewModelBase
    {
        string ModuleName = "WarpageViewModel";
        HeatMapViewModel? heatMapVM;
        WaferImageViewModel? waferImageVM;
        DotMapViewModel? dotMapVM;

        MeasureRecipe? measureRecipe;
        WarpageMeasure? warpageMeasure;

        //  单例 HeatMapUC 实例（整个应用唯一）
        private HeatMapUC _heatMapUCSingleton;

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
        private ObservableCollection<MeasureDotInfo>? measureData = new();

        private bool _isAllowClick;
        /// <summary>
        /// 是否允许点击
        /// </summary>
        public bool IsAllowClick
        {
            get => _isAllowClick;
            set { _isAllowClick = value; OnPropertyChanged(); waferImageVM!.IsAllowClick = value; }
        }

        public WarpageViewModel(IMessenger messenger)
        {
            _heatMapUCSingleton = NavService.Services!.GetRequiredKeyedService<HeatMapUC>("Warpage");
            this.heatMapVM = NavService.Services!.GetRequiredKeyedService<HeatMapViewModel>("Warpage");
            _heatMapUCSingleton.DataContext = this.heatMapVM;
            HeatMapUC = _heatMapUCSingleton;

            this.waferImageVM = NavService.Services!.GetRequiredService<WaferImageViewModel>();
            this.dotMapVM = NavService.Services!.GetRequiredKeyedService<DotMapViewModel>("Warpage");

            messenger.Register<UpdateWarpageDotMapMessage>(this, (recipient, message) => UpdateDotMap(message.Value));
            messenger.Register<UpdateWarpageHeatMapMessage>(this, (recipient, message) => UpdateHeatMap(message.Value));
            messenger.Register<UpdateWarpageWaferMapMessage>(this, (recipient, message) => UpdateWaferMap(message.Value));
            messenger.Register<ClearWarpageAllCanvasMessage>(this, (recipient, message) => ClearAllCanver());
        }

        public void LoadRecipe(MeasureRecipe recipe, string ucName)
        {
            //this.heatMapVM = NavService.Services!.GetKeyedService<HeatMapViewModel>(ucName);

            waferImageVM!.waferMatPath = Path.Combine(recipe.RecipeAttachmentPath, recipe.WaferMapInfo!.Name, recipe.WaferMapInfo.WaferMatSaveName);
            string mapPath = Path.Combine(recipe.RecipeAttachmentPath, recipe.WaferMapInfo.Name, recipe.WaferMapInfo.WaferImageSaveName);
            waferImageVM!.LoadMapImage(mapPath);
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
            waferImageVM!.ClearCanvas();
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
                waferImageVM!.DrawConcentricCircles(radius);
                dotMapVM!.DrawConcentricCircles(radius);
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
                waferImageVM!.DrawLine(x);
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
                    waferImageVM!.UpdateMeasurePoints(point);
                }
            }

        }

        // 更新测量点
        private void UpdateMeasurePoints()
        {
            int pointId = 0;
            waferImageVM!.MeasurePoints.Clear();
            foreach (var loopParam in warpageMeasure!.MeasureLoop)
            {
                double radius = Math.Round(Math.Abs(loopParam.X - 189.415) * 2, 4);
                int count = loopParam.Count;
                dotMapVM!.DrawCircleDot(radius, loopParam.Angle);
                for (int i = 0; i < count; i++)
                {
                    double angle = loopParam.Angle * i;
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
                    waferImageVM!.UpdateMeasurePoints(point);

                }
            }

        }

        // 更新点颜色
        public void UpdatePointColor(int pointIndex, bool isMeasured)
        {
            waferImageVM!.UpdatePointColor(pointIndex, isMeasured);
            dotMapVM!.UpdateDot(pointIndex, isMeasured, 0.0);

        }

        public void AddMeasurePoint()
        {
            warpageMeasure!.MeasurePoint.Clear();
            if (!warpageMeasure.IsLoopMeasure)
            {
                foreach (var point in waferImageVM!.MeasurePoints)
                {
                    warpageMeasure!.MeasurePoint.Add(new MeasureDotInfo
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
                foreach (var point in waferImageVM!.MeasurePoints)
                {
                    warpageMeasure!.MeasurePoint.Add(new MeasureDotInfo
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
            waferImageVM!.ClearCanvas();
            dotMapVM!.ClearAllShapes();
            heatMapVM!.ClearHeatmap();
        }

        /// <summary>
        /// 更新点测量数据和颜色
        /// </summary>
        /// <param name="point"></param>
        private void UpdateDotMap(MeasureDotInfo point)
        {
            if (point.Index == 0)
            {
                standardValue = point.WarpageValue;
                Application.Current.Dispatcher.Invoke(() => { MeasureData!.Clear(); });
            }

            waferImageVM!.UpdatePointColor(point.Index, true);
            dotMapVM!.UpdateDot(point.Index, true, point.WarpageValue);

            waferImageVM!.MeasurePoints.FirstOrDefault(p => p.Index == point.Index)!.WarpageValue = point.WarpageValue;
            UpdateMeasureData(point);

        }

        /// <summary>
        /// 更新热力图
        /// </summary>
        private void UpdateHeatMap(List<HeatPointInfo> heatPoint)
        {
            ObservableCollection<HeatPointInfo> controlPoints = new ObservableCollection<HeatPointInfo>();
            foreach (var item in heatPoint)
            {
                controlPoints.Add(item);
            }
            heatMapVM!.GenerateCircleHeatmap(controlPoints);

            for (int i = 0; i < MeasureData!.Count; i++)
            {
                MeasureData[i].AlgValue = heatPoint[i].AlgValue;
            }

        }

        private void UpdateDotMap()
        {
            //heatMapVM!.ClearPoints();
            for (int i = 0; i < waferImageVM!.MeasurePoints.Count; i++)
            {
                waferImageVM!.UpdatePointColor(i, false);
            }
            AddMeasurePoint();
        }

        private void UpdateMeasureData(MeasureDotInfo point)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (MeasureData != null)
                {
                    MeasureData.Add(new MeasureDotInfo() { Index = MeasureData.Count, X = point.X, Y = point.Y, R = point.R, WarpageValue = point.WarpageValue });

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
