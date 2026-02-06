
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Dm.util;
using HalconDotNet;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.CameraDebugCali;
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
using JZNB.AOI.Service.VisionService;
using JZNB.AOI.ViewTool.RecipeTool;
using LiveCharts.Maps;
using MaterialDesignColors;
using Microsoft.Extensions.DependencyInjection;
using NetTaste;
using Newtonsoft.Json.Linq;
using OpenTK.Graphics.OpenGL;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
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
        #region 界面参数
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
                OnPropertyChanged();

            }
        }

        /// <summary>
        /// 测量数据
        /// </summary>
        [ObservableProperty]
        private ObservableCollection<WarpageMeasurePosition> measureData;

        /// <summary>
        /// 选中的行
        /// </summary>
        [ObservableProperty]
        private WarpageLoopParam selectedRow;
        #endregion

        public string mapPath { get; set; }
        private bool isMeasure = false;

        private WaferMapInfo? _waferMapInfo;

        [ObservableProperty]
        private WarpageMeasure? warpageMeasure;


        private double circleRadius = 150;

        private Position2D circleCenter = new Position2D(150, 150);

        public event Action<MeasureRecipe>? SaveRecipeDataEvent;

        HeatMapViewModel? heatMapViewModel;
        IMotionService? motionService;
        IHeightMeasureSensorService? measureService;

        #region 事件
        public event Action? OnLoadMap;
        /// <summary>
        /// 更新TTVMap
        /// </summary>
        public event Action? OnCustomMapUpdate;
        /// <summary>
        /// 初始化TTVMap
        /// </summary>
        public event Action? OnWarpageMapInitialize;
        /// <summary>
        /// 更新点
        /// </summary>
        public event Action<WarpageMeasurePosition>? OnDotColorUpdate;
        #endregion



        public WarpageMeasureEditViewModel()
        {
            Title = "Warpage Measure";
            this.WarpageMeasure = new WarpageMeasure();
            MeasureData = new ObservableCollection<WarpageMeasurePosition>();
            heatMapViewModel = NavService.Services?.GetKeyedService<HeatMapViewModel>("Warpage");
            motionService = NavService.Services!.GetRequiredService<IMotionService>();

            measureService = NavService.Services!.GetRequiredService<IHeightMeasureSensorService>();
        }

        public bool CancelTeach()
        {
            isMeasure = false;
            //HTuple mat = new HTuple();
            //string matPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name, _waferMapInfo.WaferMatSaveName);
            //if (!File.Exists(matPath))
            //{
            //    LogService.Error($"文件不存在: {matPath}", "DieShiftEdit");
            //}
            ////读取矩阵
            //bool res = HalconService.ReadTupele(matPath, out mat);
            //if (!res)
            //{
            //    LogService.Error($"Mat读取失败: {matPath}", "DieShiftEdit");
            //}

            //HalconService.TileImgTrans(mat, 5319 / 2, 5305 / 2, out double y, out double x);
            //mat.Dispose();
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

            _waferMapInfo = recipe.WaferMapInfo as WaferMapInfo;
            if (_waferMapInfo == null || recipe == null)
                return;
            //获取MAP路径
            mapPath = Path.Combine(_currentRecipe.RecipeAttachmentPath, _waferMapInfo.Name, _waferMapInfo.WaferImageSaveName);

            ObservableCollection<UnitInfo> unitInfos = new ObservableCollection<UnitInfo>();

            foreach (var rowUnit in _waferMapInfo.UnitInfos)
            {
                foreach (var unit in rowUnit)
                {
                    unitInfos.Add(unit);
                }
            }
          
            LoadMap();
        }


        public bool RunTeach()
        {
            try
            {
                bool result = false;
                Application.Current.Dispatcher.Invoke(() => MeasureData.Clear());
                if (!IsCustom)
                {
                    //CreatePath();
                    IsEnable = false;
                    result = CreateLoopMeasure();
                }
                else
                {
                    IsEnable = false;
                    result = CreateRandomMeasure();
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
        /// 随机点测量
        /// </summary>
        /// <returns></returns>
        private bool CreateRandomMeasure()
        {
            try
            {
                for (int i = 0; i < WarpageMeasure!.MeasureLoop.Count; i++)
                {

                    //motionService.AxesAbsMove2D();


                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }

        }

        /// <summary>
        /// 圆环测量
        /// </summary>
        /// <returns></returns>
        private bool CreateLoopMeasure()
        {
            try
            {
                int _nextFanRingId = 0;

                int pointIndex = 0;

                for (int i = 0; i < WarpageMeasure!.MeasureLoop.Count; i++)
                {
                    double firstAngle = 0;
                    WarpageLoopParam curLoopParam = WarpageMeasure!.MeasureLoop[i];
                    double innerRadius = i == WarpageMeasure!.MeasureLoop.Count - 1 ? 0 : WarpageMeasure!.MeasureLoop[i + 1].X;
                    int count = curLoopParam.Count;
                    for (int j = 0; j < count; j++)
                    {
                        WarpageMeasurePosition point = WarpageMeasure.MeasurePoint[pointIndex];
                        motionService!.AxisX!.MoveAbsolute(curLoopParam.X);
                        motionService!.AxisR!.MoveAbsolute(point.R);

                        MeasureCurrentValue = new Random().NextDouble();


                        if (j == 0)
                            firstAngle = point.R;
                        UpdateDotColor(point);

                        double curAngle = point.R;

                        double nextAngle = j == count - 1 ? firstAngle : WarpageMeasure.MeasurePoint[pointIndex + 1].R;

                        var fan2 = new FanRing(_nextFanRingId++, circleCenter.X, circleCenter.Y, curLoopParam.X / 2)
                        {
                            StartAngle = curAngle,
                            EndAngle = nextAngle,
                            InnerRadius = innerRadius / 2,
                            BaseHeatValue = MeasureCurrentValue,
                            Vertex1Heat = MeasureCurrentValue,
                            Vertex2Heat = MeasureCurrentValue,
                            Vertex3Heat = MeasureCurrentValue,
                            Vertex4Heat = MeasureCurrentValue
                        };
                        List<FanRing> fanRings = new List<FanRing>();
                        fanRings.Add(fan2);
                        heatMapViewModel!.CreateSectorRegionAsync(fanRings);
                        pointIndex++;
                        Thread.Sleep(500);
                    }
                }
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
                    MeasureData.Add(new WarpageMeasurePosition() { Index = MeasureData.Count, X = position2D.X, R = position2D.Y, WarpageValue = WarpageValue });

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
        private void CreatePath()
        {
            try
            {
                heatMapViewModel!.ClearPoints();
                UpdateCustomMap();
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
                 //warpageMapVM!.ClearAll();
             });
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void AddLoop()
        {
            WarpageLoopParam loopParam = new WarpageLoopParam { Index = WarpageMeasure!.MeasureLoop.Count + 1, X = 0, Angle = 0 };
            WarpageMeasure.MeasureLoop.Add(loopParam);
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void DeleteLoop()
        {

            WarpageMeasure!.MeasureLoop.Remove(SelectedRow);

        }
        [RelayCommand]
        private void StartMeasure()
        {
            if (isMeasure) return;
            isMeasure = true;
            Task.Run(() =>
            {
                while (true)
                {
                    if (!isMeasure)
                        break;
                    MeasureCurrentValue = measureService.StartOneAcquisition().measureValue;
                    Thread.Sleep(500);
                }
            });
        }

        private bool CanExecute()
        {
            return IsEnable;
        }

        private void UpdateCustomMap()
        {
            Task.Run(() => { OnCustomMapUpdate?.Invoke(); });
        }
        private void LoadMap()
        {
            Task.Run(() => { OnLoadMap?.Invoke(); });
        }
        private void UpdateDotColor(WarpageMeasurePosition point)
        {
            Task.Run(() => { OnDotColorUpdate?.Invoke(point); });
        }

        private void CalculateStagePoint()
        {
            for (int i = 0; i < WarpageMeasure!.MeasureLoop.Count; i++)
            {

            }
        }

    }

}
