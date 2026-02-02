
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dm.util;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.Views.Map;
using JZNB.AOI.Globals;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Camera;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Warpage.ViewModel;
using JZNB.AOI.Recipe.Warpage.Views;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.ViewTool.RecipeTool;
using MaterialDesignColors;
using Microsoft.Extensions.DependencyInjection;
using NetTaste;
using Newtonsoft.Json.Linq;
using OpenTK.Graphics.OpenGL;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.Intrinsics.X86;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using static Emgu.Util.Platform;

namespace JZNB.AOI.Recipe.Warpage.ViewModel
{
    public partial class WarpageMeasureEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        public string ModuleName { get; set; } = "WarpageMeasureEditViewModel";
        /// <summary>
        /// 环数
        /// </summary>
        [ObservableProperty]
        private int measureLoopNumber = 1;

        /// <summary>
        /// 每环点数
        /// </summary>
        [ObservableProperty]
        private int loopPositionCount = 1;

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
        /// 当前测量值
        /// </summary>
        [ObservableProperty]
        private double measureCurrentValue;

        /// <summary>
        /// 默认测量点位
        /// </summary>
        private List<Position2D> defaultMeasurePosition = new List<Position2D>();

        /// <summary>
        /// 是否忙碌
        /// </summary>
        [ObservableProperty]
        private bool isBusy;

        [ObservableProperty]
        private bool isEnable = true;

        /// <summary>
        /// 默认测量
        /// </summary>
        private bool isDefault;
        public bool IsDefault
        {
            get { return isDefault; }
            set
            {
                isDefault = value;
                OnPropertyChanged();

            }
        }
        /// <summary>
        /// 自定义测量
        /// </summary>
        private bool isCustom;
        public bool IsCustom
        {
            get { return isCustom; }
            set
            {
                isCustom = value;
                warpageMapVM!.isCustom = value;
                OnPropertyChanged();

            }
        }

        /// <summary>
        /// 测量数据
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<WarpageMeasurePosition> measureData;


        private WaferMapInfo? _waferMapInfo;

        [ObservableProperty]
        private WarpageMeasure? warpageMeasure;

        [ObservableProperty]
        private WarpageMeasureLoop? selectedRow;

        /// <summary>
        /// 自定义点位信息
        /// </summary>
        [ObservableProperty]
        ObservableCollection<UnitInfo> unitInfos = new ObservableCollection<UnitInfo>();


        private double circleRadius = 150;

        private Position2D circleCenter = new Position2D(150, 150);

        public event Action<MeasureRecipe>? SaveRecipeDataEvent;

        HeatMapViewModel? heatMapViewModel;
        WarpageMapViewModel? warpageMapVM;
        IMotionService? motionService;
        IHeightMeasureSensorService? heightMeasureSensorService;
        public WarpageMeasureEditViewModel()
        {
            Title = "Warpage Measure";
            this.WarpageMeasure = new WarpageMeasure();
            MeasureData = new ObservableCollection<WarpageMeasurePosition>();
            heatMapViewModel = NavService.Services?.GetKeyedService<HeatMapViewModel>("Warpage");
            warpageMapVM = new WarpageMapViewModel();
            motionService = NavService.Services!.GetRequiredService<IMotionService>();

            heightMeasureSensorService = NavService.Services!.GetRequiredService<IHeightMeasureSensorService>();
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
            WarpageMeasure = _currentRecipe.WarpageMeasure;

            //加载数据到界面
            IsDefault = WarpageMeasure.IsDefault;
            IsCustom = !WarpageMeasure.IsDefault;
            warpageMapVM!.unitInfos = WarpageMeasure.UnitInfos;
            _waferMapInfo = recipe.WaferMapInfo as WaferMapInfo;
            if (_waferMapInfo == null || recipe == null)
                return;
            ObservableCollection<UnitInfo> unitInfos = new ObservableCollection<UnitInfo>();

            foreach (var rowUnit in _waferMapInfo.UnitInfos)
            {
                foreach (var unit in rowUnit)
                {
                    unitInfos.Add(unit);
                }
            }
            warpageMapVM!.ItemsSource = unitInfos;
            UnitInfos = unitInfos;
            warpageMapVM.InitializeGrid(_waferMapInfo.MapRow, _waferMapInfo.MapColumn);
        }


        public bool RunTeach()
        {
            try
            {
                bool result = false;
                Application.Current.Dispatcher.Invoke(() => MeasureData.Clear());
                if (!IsCustom)
                {
                    CreatePath().Wait();
                    IsEnable = false;
                    result = CreateDefaultData();
                }
                else
                {
                    IsEnable = false;
                    result = CreateCustomizeData();
                }

                IsEnable = true;
                return result;
            }
            catch (Exception ex)
            {
                IsEnable = true;
                return false;
            }

        }

        /// <summary>
        /// 自定义测量
        /// </summary>
        /// <returns></returns>
        private bool CreateCustomizeData()
        {
            try
            {
                foreach (var item in warpageMapVM!.unitInfos)
                {
                    //移动到测量位置   
                    motionService!.AxesAbsMove2D(item.StagePosition);
                    //开始测量
                    //double measureValue = heightMeasureSensorService!.StartOneAcquisition()[0];
                    MeasureCurrentValue = new Random().NextDouble();
                    //存数据到集合
                    Task taskData = Task.Run(() =>
                    {
                        UpdateMeasureData(item.StagePosition, MeasureCurrentValue);
                    });
                    Task taskMap = Task.Run(() =>
                    {
                        warpageMapVM!.UpdateCellColor(item.Row, item.Column, MeasureCurrentValue);
                    });
                    Task taskHeat = Task.Run(() =>
                    {
                        heatMapViewModel!.CreateCircleRegion(Convert.ToInt32(item.StagePosition.X), Convert.ToInt32(item.StagePosition.Y), 5, MeasureCurrentValue, 1);
                    });
                    Task.WaitAll(taskMap, taskHeat);
                }
                CalculateMeasureData();
                return true;
            }
            catch (Exception)
            {
                return false;
            }

        }

        /// <summary>
        /// 默认测量（圆环）
        /// </summary>
        /// <returns></returns>
        private bool CreateDefaultData()
        {
            try
            {
                int _nextFanRingId = 0;
                int circleIndex = 0;
                double radiusDistance = circleRadius / MeasureLoopNumber;

                for (int j = 0; j < MeasureLoopNumber; j++)
                {
                    LoopPositionCount = WarpageMeasure.WarpageMeasureLoop[j].PositionCount;
                    for (int i = 0; i < LoopPositionCount; i++)
                    {
                        //移动到测量位置   
                        //Position2D pos = defaultMeasurePosition[j * LoopPositionCount + i];
                        //motionService!.AxesAbsMove2D(pos);
                        //开始测量

                        MeasureCurrentValue = /*heightMeasureSensorService!.StartOneAcquisition()[0]*/new Random().NextDouble();

                        //存数据到集合
                        //Task taskData = Task.Run(() =>
                        //{
                        //    UpdateMeasureData(pos, MeasureCurrentValue);
                        //});
                        //修改map颜色
                        //Task taskMap = Task.Run(() => { warpageMapVM!.UpdataCircleColor(circleIndex++, pos, MeasureCurrentValue); });

                        //创建扇形区域填充热图
                        int angleIncrement = 360 / LoopPositionCount;
                        var fan2 = new FanRing(_nextFanRingId++, circleCenter.X, circleCenter.Y, circleRadius - radiusDistance * j)
                        {
                            StartAngle = i * angleIncrement,
                            EndAngle = i * angleIncrement + angleIncrement,
                            InnerRadius = (circleRadius - radiusDistance * (j + 1)),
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
                        //Task.WaitAll(taskMap, taskData);
                    }
                }
                //CalculateMeasureData();
                return true;

            }
            catch (OperationCanceledException ex)
            {
                return false;
            }
        }

        private void CalculateMeasureData()
        {
            MeasureMaxValue = MeasureData.Max(x => x.WarpageValue);
            MeasureMinValue = MeasureData.Min(x => x.WarpageValue);
            MeasureDifferentialValue = MeasureMaxValue - MeasureMinValue;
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
                WarpageMeasure!.IsEnable = true;
                WarpageMeasure.IsDefault = IsDefault;
                if (IsCustom)
                    WarpageMeasure.UnitInfos = warpageMapVM!.unitInfos;
                //_dieShift.ShiftRange = ra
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

        private void UpdateMeasureData(Position2D position2D, double WarpageValue)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (MeasureData != null)
                {
                    MeasureData.Add(new WarpageMeasurePosition() { Index = MeasureData.Count, PositionX = position2D.X, PositionY = position2D.Y, WarpageValue = WarpageValue });

                }
            });

        }
        private List<CirclePoint> CalculateCirclePositions(Position2D centre, double radius, int angleStep)
        {
            var list = new List<CirclePoint>();
            double cx = centre.X;
            double cy = centre.Y;
            for (int angle = 0; angle < 360; angle += angleStep)
            {
                double rad = angle * Math.PI / 180;
                int x = (int)Math.Round(cx + radius * Math.Cos(rad));
                int y = (int)Math.Round(cy + radius * Math.Sin(rad));
                list.Add(new CirclePoint { Angle = angle, X = x, Y = y });
            }
            return list;
        }
        private int ClampDouble(double x1, double y1, double x2, double y2)
        {

            double xDiffSquare = Math.Pow(x2 - x1, 2);
            double yDiffSquare = Math.Pow(y2 - y1, 2);

            //求和后开平方根，得到两点间距离
            return Convert.ToInt16(Math.Sqrt(xDiffSquare + yDiffSquare));
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private async Task CreatePath()
        {
            try
            {
                await ClearAll();
                MeasureLoopNumber = WarpageMeasure.WarpageMeasureLoop.Count;

                double radiusDistance = circleRadius / MeasureLoopNumber;
                int index = 0;
                for (int i = 0; i < MeasureLoopNumber; i++)
                {
                    int angleIncrement = 360 / WarpageMeasure.WarpageMeasureLoop[i].PositionCount;
                    //生成MAP轨迹
                    double radius = 150 - (radiusDistance * i);
                    var pts = CalculateCirclePositions(new Position2D(150, 150), radius, angleIncrement);

                    foreach (var item in pts)
                    {
                        warpageMapVM!.DrawPositionCircle((item.X) * 2, (item.Y) * 2, 5, index++);
                    }
                    //生成运动轨迹
                    pts = CalculateCirclePositions(new Position2D(187, 254), radius, angleIncrement);
                    foreach (var item in pts)
                    {
                        defaultMeasurePosition.Add(new Position2D(item.X, item.Y));
                    }
                }
            }
            catch (Exception ex)
            {
                LogService.Warn("生成轨迹失败", ModuleName);
            }

        }
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private async Task ClearAll()
        {
            await Task.Run(() =>
             {

                 heatMapViewModel!.ClearPoints();
                 defaultMeasurePosition.clear();
                 warpageMapVM!.ClearAll();
             });
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void AddLoop()
        {

            WarpageMeasureLoop warpageMeasureLoop = new WarpageMeasureLoop { Index = WarpageMeasure!.WarpageMeasureLoop.Count + 1, PositionCount = 1 };
            WarpageMeasure.WarpageMeasureLoop.Add(warpageMeasureLoop);
        }
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void DeleteLoop()
        {

            WarpageMeasure.WarpageMeasureLoop.Remove(SelectedRow);
            int index = 1;
            WarpageMeasure.WarpageMeasureLoop.Select((item, index) => new { item, index })
                                             .ToList()
                                             .ForEach(x => x.item.Index = x.index + 1);
        }

        private bool CanExecute()
        {
            return IsEnable;
        }
    }

}
