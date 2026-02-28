using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CsvHelper.Configuration;
using Dm;
using HandyControl.Controls;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.HeatMap;
using JZNB.AOI.Controls.ViewModels.Map;
using JZNB.AOI.Model;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Warpage.ViewModel;
using JZNB.AOI.Recipe.Warpage.Views;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using ScottPlot.MultiplotLayouts;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Recipe.TTV.ViewModel
{
    public partial class TTVMeasureEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        public event Action<MeasureRecipe>? SaveRecipeDataEvent;
        public string ModuleName { get; set; } = "WarpageMeasureEditViewModel";

        [ObservableProperty]
        private TTVMeasure? tTVMeasure;
        /// <summary>
        /// 当前测量值
        /// </summary>
        [ObservableProperty]
        private double measureCurrentValue;
        [ObservableProperty]
        private TTVMeasureLoopData? selectedRow;
        /// <summary>
        /// 测量最大值
        /// </summary>
        [ObservableProperty]
        private double measureMaxValue;
        /// <summary>
        /// 测量最小值
        /// </summary>
        [ObservableProperty]
        private double measureMinValue;

        /// <summary>
        /// 测量差值
        /// </summary>
        [ObservableProperty]
        private double measureDifferentialValue;
        /// <summary>
        /// 测量数据
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<SynchronousMeasureData> measureData;


        private Position2D circleCenter = new Position2D(150, 150);
        private double circleRadius = 150;
        private List<TTVMeasureLoopData> needLoopData = new();



        HeatMapViewModel? heatMapViewModel;

        #region 事件
        /// <summary>
        /// 更新TTVMap
        /// </summary>
        public event Action? OnTTVMapUpdate;
        /// <summary>
        /// 初始化TTVMap
        /// </summary>
        public event Action? OnTTVMapInitialize;
        /// <summary>
        /// 更新点
        /// </summary>
        public event Action<TTVCirclePoint>? OnPointMapUpdate;
        #endregion


        public TTVMeasureEditViewModel()
        {
            Title = "TTV Measure";
            this.TTVMeasure = new TTVMeasure();
            MeasureData = new ObservableCollection<SynchronousMeasureData>();
            heatMapViewModel = NavService.Services?.GetKeyedService<HeatMapViewModel>("TTV");
        }

        public bool CancelTeach()
        {
            return true;
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            if (_currentRecipe != null && recipe.RecipeName == _currentRecipe.RecipeName)
                return;

            _currentRecipe = recipe;
            this.TTVMeasure = _currentRecipe.TTVMeasure;
            //加载数据到界面
            TTVMapInitialize();
            return;
        }

        public bool RunTeach()
        {
            CreateDefaultData();
            return true;
        }

        public bool SaveRecipeData()
        {
            if (_currentRecipe == null)
            {
                LogService.Error("DieShiftEditViewModel SaveRecipeData Error: current recipe is null", ModuleName);
                return false;
            }
            try
            {
                TTVMeasure!.IsEnable = true;

                SaveRecipeDataEvent?.Invoke(_currentRecipe);
            }
            catch (Exception ex)
            {

            }

            return true;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            return;
        }
        public void LoadedView(object sender, RoutedEventArgs e)
        {

        }
        #region RelayCommand
        [RelayCommand]
        private void AddLoop()
        {
            TTVMeasureLoopData ttvMeasureLoopData = new TTVMeasureLoopData
            {
                Index = this.TTVMeasure!.MeasureLoopData.Count + 1,
                XAxisPosition = 0.0,
                AngleSpace = 0.0,
            };
            this.TTVMeasure!.MeasureLoopData.Add(ttvMeasureLoopData);
        }

        [RelayCommand]
        private void DeleteLoop()
        {
            if (SelectedRow != null)
            {
                this.TTVMeasure!.MeasureLoopData.Remove(SelectedRow);
            }
        }
        [RelayCommand]
        private void CreatePath()
        {
            TTVMapUpdate();
        }

        #endregion

        #region 私有方法
        private void TTVMapUpdate()
        {
            Task.Run(() => { OnTTVMapUpdate?.Invoke(); });
        }
        private void TTVMapInitialize()
        {
            Task.Run(() => { OnTTVMapInitialize?.Invoke(); });
        }
        private void PointMapUpdate(TTVCirclePoint point)
        {
            Task.Run(() => { OnPointMapUpdate?.Invoke(point); });
        }
        /// <summary>
        /// 获取选择的点
        /// </summary>
        private void GetSelectedPoints()
        {
            needLoopData.Clear();
            foreach (var datas in this.TTVMeasure!.MeasureLoopData)
            {
                ObservableCollection<TTVCirclePoint> points = new ObservableCollection<TTVCirclePoint>();
                foreach (var point in datas.CirclePoint)
                {
                    if (point.IsSelected)
                    {
                        points.Add(point);
                    }
                }
                TTVMeasureLoopData loopData = new TTVMeasureLoopData
                {
                    Index = datas.Index,
                    XAxisPosition = datas.XAxisPosition,
                    AngleSpace = datas.AngleSpace,
                    CirclePoint = points
                };
                needLoopData.Add(loopData);
            }
        }

        /// <summary>
        /// 默认测量（圆环）
        /// </summary>
        /// <returns></returns>
        private bool CreateDefaultData()
        {
            //Task.Run(() =>
            //{
            //    try
            //    {
            //        GetSelectedPoints();
            //        //heatMapViewModel!.ClearPoints();
            //        Application.Current.Dispatcher.Invoke(() => { MeasureData.Clear(); });

            //        int _nextFanRingId = 0;
            //        for (int i = 0; i < needLoopData.Count; i++)
            //        {
            //            TTVMeasureLoopData curData = needLoopData[i];
            //            double innerRadius = i == needLoopData.Count - 1 ? 0 : needLoopData[i + 1].XAxisPosition;
            //            for (int j = 0; j < curData.CirclePoint.Count; j++)
            //            {
            //                MeasureCurrentValue = new Random().NextDouble();
            //                TTVCirclePoint point = curData.CirclePoint[j];
            //                double xPos = 0.0;
            //                double rPos = 0.0;
            //                Application.Current.Dispatcher.Invoke(() =>
            //                {
            //                    MeasureData.Add(new SynchronousMeasureData(point.Id, xPos, rPos, MeasureCurrentValue));
            //                });

            //                PointMapUpdate(point);
            //                double curAngle = point.Angle;
            //                double nextAngle = j == curData.CirclePoint.Count - 1 ? curData.CirclePoint[0].Angle : curData.CirclePoint[j + 1].Angle;

            //                var fan2 = new FanRing(_nextFanRingId++, circleCenter.X, circleCenter.Y, curData.XAxisPosition / 2)
            //                {
            //                    StartAngle = curAngle,
            //                    EndAngle = nextAngle,
            //                    InnerRadius = innerRadius / 2,
            //                    BaseHeatValue = MeasureCurrentValue,
            //                    Vertex1Heat = MeasureCurrentValue,
            //                    Vertex2Heat = MeasureCurrentValue,
            //                    Vertex3Heat = MeasureCurrentValue,
            //                    Vertex4Heat = MeasureCurrentValue
            //                };
            //                List<FanRing> fanRings = new List<FanRing>();
            //                fanRings.Add(fan2);
            //                heatMapViewModel!.CreateSectorRegion(fanRings);
            //                Thread.Sleep(500);
            //            }
            //        }
            //        CalculateMeasureData();
            //    }
            //    catch (OperationCanceledException) { return; }
            //});
            return true;
        }

        private void CalculateMeasureData()
        {
            MeasureMaxValue = MeasureData.Max(x => x.CurMeasureValue);
            MeasureMinValue = MeasureData.Min(x => x.CurMeasureValue);
            MeasureDifferentialValue = MeasureMaxValue - MeasureMinValue;
        }
        #endregion
    }
}
