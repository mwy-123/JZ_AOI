using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Dm;
using JZNB.AOI.Common;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Warpage.ViewModel;
using JZNB.AOI.Recipe.Warpage.Views;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Recipe.TTV.ViewModel
{
    public partial class TTVMeasureEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        public event Action<MeasureRecipe>? SaveRecipeDataEvent;

        [ObservableProperty]
        private TTVMeasure? tTVMeasure;
        /// <summary>
        /// 当前测量值
        /// </summary>
        [ObservableProperty]
        private double measureCurrentValue;

        private Position2D circleCenter = new Position2D(150, 150);
        private double circleRadius = 150;

        [ObservableProperty]
        private TTVMeasureLoopData? selectedRow;
        HeatMapViewModel? heatMapViewModel;

        public TTVMeasureEditViewModel()
        {
            Title = "TTV Measure";
            this.TTVMeasure = new TTVMeasure();
            heatMapViewModel = NavService.Services?.GetKeyedService<HeatMapViewModel>("TTV");
        }

        public bool CancelTeach()
        {
            return true;
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            return;
        }

        public bool RunTeach()
        {
            CreateDefaultData();
            return true;
        }

        public bool SaveRecipeData()
        {
            return true;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            return;
        }

        /// <summary>
        /// 默认测量（圆环）
        /// </summary>
        /// <returns></returns>
        private bool CreateDefaultData()
        {
            Task.Run(() =>
            {
                try
                {
                    heatMapViewModel!.ClearPoints();
                    int _nextFanRingId = 0;
                    for (int i = 0; i < this.TTVMeasure!.MeasureLoopData.Count; i++)
                    {
                        TTVMeasureLoopData curData = this.TTVMeasure!.MeasureLoopData[i];
                        double innerRadius = i == this.TTVMeasure!.MeasureLoopData.Count - 1 ? 0 : this.TTVMeasure!.MeasureLoopData[i + 1].XAxisPosition;
                        for (int j = 0; j < curData.Measurepoints.Count; j++)
                        {
                            double curAngle = curData.Measurepoints[j];
                            double nextAngle = j == curData.Measurepoints.Count - 1 ? curData.Measurepoints[0] : curData.Measurepoints[j + 1];
                            MeasureCurrentValue = new Random().NextDouble();
                            var fan2 = new FanRing(_nextFanRingId++, circleCenter.X, circleCenter.Y, curData.XAxisPosition)
                            {
                                StartAngle = curAngle,
                                EndAngle = nextAngle,
                                InnerRadius = innerRadius,
                                BaseHeatValue = MeasureCurrentValue,
                                Vertex1Heat = MeasureCurrentValue,
                                Vertex2Heat = MeasureCurrentValue,
                                Vertex3Heat = MeasureCurrentValue,
                                Vertex4Heat = MeasureCurrentValue
                            };
                            List<FanRing> fanRings = new List<FanRing>();
                            fanRings.Add(fan2);
                            heatMapViewModel!.CreateSectorRegionAsync(fanRings);
                            Thread.Sleep(500);
                        }
                    }
                }
                catch (OperationCanceledException) { return; }
            });
            return true;
        }

        [RelayCommand]
        private void AddLoop()
        {
            TTVMeasureLoopData ttvMeasureLoopData = new TTVMeasureLoopData
            {
                Index = this.TTVMeasure!.MeasureLoopData.Count + 1,
                XAxisPosition = 0.0,
                AngleSpace = 0.0,
                MeasuringPointCount = 0
            };
            this.TTVMeasure!.MeasureLoopData.Add(ttvMeasureLoopData);
        }




    }
}
