using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Map.HeatMapAndDotMap;
using JZNB.AOI.Controls.ViewModels.Warpage;
using JZNB.AOI.Controls.Views.Map.HeatMapAndDotMap;
using JZNB.AOI.Controls.Views.Warpage;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.WarpageAndTTV;
using JZNB.AOI.NavContainer;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Controls.ViewModels.TTV
{
    public partial class TTVMapViewModel : ViewModelBase
    {
        string ModuleName { get { return "TTVMapViewModel"; } }

        MeasureRecipe? measureRecipe;
        TTVMeasure? ttvMeasure;

        //  单例 HeatMapUC 实例（整个应用唯一）
        private HeatMapUC _heatMapUCSingleton;

        private UIElement heatMapUC;

        public UIElement HeatMapUC
        {
            get { return heatMapUC; }
            set { heatMapUC = value; }
        }
        /// <summary>
        /// 测量数据
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<MeasureDotInfo>? measureData = new();

        #region 服务
        HeatMapViewModel? heatMapVM;
        DotMapViewModel? dotMapVM;
        #endregion
        public TTVMapViewModel(IMessenger messenger)
        {
            _heatMapUCSingleton = NavService.Services!.GetRequiredKeyedService<HeatMapUC>("TTV");
            this.heatMapVM = NavService.Services!.GetRequiredKeyedService<HeatMapViewModel>("TTV");
            _heatMapUCSingleton.DataContext = this.heatMapVM;
            HeatMapUC = _heatMapUCSingleton;
            this.dotMapVM = NavService.Services!.GetRequiredKeyedService<DotMapViewModel>("TTV");

            messenger.Register<UpdateTTVDotMapMessage>(this, (recipient, message) => UpdateDotMap(message.Value));
            messenger.Register<UpdateTTVHeatMapMessage>(this, (recipient, message) => UpdateHeatMap(message.Value));
            messenger.Register<UpdateTTVWaferMapMessage>(this, (recipient, message) => UpdateWaferMap(message.Value));
        }
        /// <summary>
        /// 更新点测量数据和颜色
        /// </summary>
        /// <param name="point"></param>
        private void UpdateDotMap(MeasureDotInfo point)
        {
            dotMapVM!.UpdateDot(point.Index, true, point.WarpageValue);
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
        /// <summary>
        /// 更新Wafer Map
        /// </summary>
        public void UpdateWaferMap(MeasureRecipe recipe)
        {
            this.measureRecipe = recipe;
            ttvMeasure = recipe.TTVMeasure;


            ClearAllCanver();
            DrawConcentricCircles();
            UpdateMeasurePoints();
            AddMeasurePoint();

        }
        /// <summary>
        /// 清除点图和热力图
        /// </summary>
        public void ClearAllCanver()
        {
            Application.Current.Dispatcher.Invoke(() =>
            { MeasureData!.Clear(); });

            dotMapVM!.ClearAllShapes();
            heatMapVM!.ClearHeatmap();
        }
        /// <summary>
        /// 绘制同心圆
        /// </summary>
        private void DrawConcentricCircles()
        {
            // 绘制新的同心圆
            foreach (var loopParam in ttvMeasure!.MeasureLoop)
            {
                double radius = Math.Round(Math.Abs(loopParam.X - 189.415) * 2, 4);
                dotMapVM!.DrawConcentricCircles(radius);
            }
        }

        /// <summary>
        /// 更新测量点
        /// </summary>
        private void UpdateMeasurePoints()
        {

            foreach (var loopParam in ttvMeasure!.MeasureLoop)
            {
                double radius = Math.Round(Math.Abs(loopParam.X - 189.415) * 2, 4);
                dotMapVM!.DrawCircleDot(radius, loopParam.Angle);

            }
        }

        public void AddMeasurePoint()
        {
            ttvMeasure!.MeasurePoint.Clear();

            foreach (var point in dotMapVM!.Points)
            {
                ttvMeasure!.MeasurePoint.Add(new MeasureDotInfo
                {
                    Index = point.Id,
                    X = point.X,
                    R = point.Angle
                });
            }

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
    }
}
