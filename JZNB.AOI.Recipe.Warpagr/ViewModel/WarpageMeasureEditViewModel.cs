
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Map;
using JZNB.AOI.Controls.Views.Map.Warpage;
using JZNB.AOI.Globals;
using JZNB.AOI.Model;
using JZNB.AOI.Model.Motion;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.EAP;
using JZNB.AOI.Service.Recipe;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Windows;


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
        /// 容差上限
        /// </summary>
        [ObservableProperty]
        private double allowanceUpperLimit;

        /// <summary>
        /// 容差下限
        /// </summary>
        [ObservableProperty]
        private double allowanceLowerLimit;

        /// <summary>
        /// 当前测量值
        /// </summary>
        [ObservableProperty]
        private double measureCurrentValue;

        /// <summary>
        /// 默认测量点位
        /// </summary>
        private List<Position2D> defaultMeasurePosition = new List<Position2D>();


        [ObservableProperty]
        private bool isEnable = true;

        [ObservableProperty]
        private int loopCount = 30;
        /// <summary>
        /// 最小角度间隔
        /// </summary>
        private double angleSpace = 10;

        [ObservableProperty]
        private bool isRowMeasure;


        private bool isLoopMeasure;
        /// <summary>
        /// 是否选中圆环测量方式
        /// </summary>
        public bool IsLoopMeasure
        {
            get { return isLoopMeasure; }
            set
            {
                isLoopMeasure = value;
                OnPropertyChanged();
                if (WarpageMeasure != null)
                    WarpageMeasure.IsLoopMeasure = value;
            }
        }


        private bool isLineMeasure;
        /// <summary>
        /// 是否选中直线测量方式
        /// </summary>
        public bool IsLineMeasure
        {
            get { return isLineMeasure; }
            set
            {
                isLineMeasure = value;
                OnPropertyChanged();
                if (WarpageMeasure != null)
                    WarpageMeasure.IsLineMeasure = value;
            }
        }

        private bool isRandomMeasure;
        /// <summary>
        /// 是否选中随机测量方式
        /// </summary>

        public bool IsRandomMeasure
        {
            get { return isRandomMeasure; }
            set
            {
                isRandomMeasure = value;
                OnPropertyChanged();
                if (WarpageMeasure != null)
                    WarpageMeasure.IsRandomMeasure = value;
            }
        }

        /// <summary>
        /// 选中的行
        /// </summary>
        [ObservableProperty]
        private WarpageLoopParam? selectedRow;
        [ObservableProperty]
        private WarpageRowParam? selectedRow_Row;
        #endregion


        private bool isMeasure = false;

        public WaferMapInfo? waferMapInfo;

        [ObservableProperty]
        private WarpageMeasure? warpageMeasure;

        private bool _isAllowClick;
        /// <summary>
        /// 是否允许点击
        /// </summary>
        public bool IsAllowClick
        {
            get => _isAllowClick;
            set { _isAllowClick = value; OnPropertyChanged(); warpageVM!.IsAllowClick = value; }
        }

        public event Action<MeasureRecipe>? SaveRecipeDataEvent;

        #region 服务
        IHeightMeasureSensorService? measureService;
        IRecipeService? recipeService;
        WarpageViewModel? warpageVM;
        #endregion

        public WarpageMeasureEditViewModel()
        {
            Title = "Warpage Measure";
            this.WarpageMeasure = new WarpageMeasure();

            measureService = NavService.Services!.GetRequiredService<IHeightMeasureSensorService>();
            recipeService = NavService.Services!.GetRequiredKeyedService<IRecipeService>("Warpage");

            warpageVM = NavService.Services!.GetRequiredService<WarpageViewModel>();
           
        }
        #region 实现接口

        public bool CancelTeach()
        {
            isMeasure = false;

            return true;
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            if (CurrentRecipe != null && recipe.RecipeName == CurrentRecipe.RecipeName)
                return;

            CurrentRecipe = recipe;
            WarpageMeasure = CurrentRecipe.WarpageMeasure;

            //加载数据到界面
            IsLoopMeasure = WarpageMeasure.IsLoopMeasure;
            IsRandomMeasure = !WarpageMeasure.IsLoopMeasure;

            waferMapInfo = recipe.WaferMapInfo as WaferMapInfo;
            if (waferMapInfo == null || recipe == null)
                return;
            //获取MAP路径

            ObservableCollection<UnitInfo> unitInfos = new ObservableCollection<UnitInfo>();

            foreach (var rowUnit in waferMapInfo.UnitInfos)
            {
                foreach (var unit in rowUnit)
                {
                    unitInfos.Add(unit);
                }
            }

            warpageVM!.LoadRecipe(CurrentRecipe, "Warpage");

        }

        public bool RunTeach()
        {
            try
            {
                bool result = false;
                WarpageMeasure!.AllowanceUpperLimit = AllowanceUpperLimit;
                WarpageMeasure.AllowanceLowerLimit = AllowanceLowerLimit;
                result = recipeService!.Run(CurrentRecipe,new CancellationTokenSource());
                CalculateMeasureData();
                return result;
            }
            catch (Exception ex)
            {
                IsEnable = true;
                return false;
            }

        }

        public bool SaveRecipeData()
        {
            if (CurrentRecipe == null)
            {
                LogService.Error("DieShiftEditViewModel SaveRecipeData Error: current recipe is null", ModuleName);
                return false;
            }
            try
            {
                WarpageMeasure!.IsEnable = true;
                WarpageMeasure.AllowanceUpperLimit = AllowanceUpperLimit;
                WarpageMeasure.AllowanceLowerLimit = AllowanceLowerLimit;
                SaveRecipeDataEvent?.Invoke(CurrentRecipe);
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
        #endregion


        private void CalculateMeasureData()
        {
            MeasureMaxValue = warpageVM!.MeasureData!.Max(x => x.WarpageValue);
            MeasureMinValue = warpageVM.MeasureData!.Min(x => x.WarpageValue);
            MeasureDifferentialValue = MeasureMaxValue - MeasureMinValue;
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private async Task CreatePath()
        {
            try
            {
                await Task.Run(() =>
                 {
                     warpageVM!.UpdateWaferMap(CurrentRecipe);
                 });

            }
            catch (Exception ex)
            {
                LogService.Warn("生成轨迹失败" + ex.Message, ModuleName);
            }

        }
        [RelayCommand(CanExecute = nameof(CanExecute))]
        private async Task ClearAll()
        {
            await Task.Run(() =>
             {
                 WarpageMeasure!.MeasurePoint.Clear();
                 warpageVM!.ClearAllCanver();

             });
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
                    MeasureCurrentValue = measureService!.StartOneAcquisition().measureValue;
                    Thread.Sleep(500);
                }
            });
        }

        [RelayCommand]
        private async Task RecoverPath()
        {
            await Task.Run(() =>
              {
                  Application.Current.Dispatcher.Invoke(() =>
                  {
                      WarpageMeasure!.MeasureLoop.Clear();

                      LoopCount = 30;
                      for (int i = 0; i < LoopCount; i++)
                      {
                          WarpageLoopParam warpageLoop = new WarpageLoopParam
                          {
                              Index = i,
                              X = 189.415 + (150 - (150 / LoopCount) * i),
                              Angle = angleSpace * (i + 1)
                          };

                          WarpageMeasure!.MeasureLoop.Add(warpageLoop);
                      }
                  });
              });
        }

        #region 表格右键菜单

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void AddLoopData()
        {
            WarpageLoopParam loopParam = new WarpageLoopParam { Index = WarpageMeasure!.MeasureLoop.Count + 1, X = 0, Angle = 0 };
            WarpageMeasure.MeasureLoop.Add(loopParam);
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void DeleteLoopData(WarpageLoopParam? data)
        {
            if (data == null) return;
            MessageBoxResult result = MessageBox.Show("确定要删除当前环数据吗？", "确认", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                LogService.Info($"DeleteAllowanceData,Stage_X:{data.X} Stage_R:{data.Angle}", ModuleName);
                WarpageMeasure!.MeasureLoop.Remove(data);
            }
            else
            {
                return;
            }
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void AddLineData()
        {
            WarpageRowParam rowParam = new WarpageRowParam { Index = WarpageMeasure!.MeasureRow.Count + 1, X = 0, Y = 0 };
            WarpageMeasure.MeasureRow.Add(rowParam);
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void DeleteLineData(WarpageRowParam? data)
        {
            if (data == null) return;
            MessageBoxResult result = MessageBox.Show("确定要删除当前线数据吗？", "确认", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                LogService.Info($"DeleteAllowanceData,Stage_X:{data.X} Stage_Y:{data.Y}", ModuleName);
                WarpageMeasure!.MeasureRow.Remove(data);
            }
            else
            {
                return;
            }
        }


        [RelayCommand(CanExecute = nameof(CanExecute))]
        public void AddAllowanceData()
        {
            AllowanceTable allowanceTable = new AllowanceTable { Index = WarpageMeasure!.AllowanceTables.Count + 1, LowerLimit = 0, UpperLimit = 0 };
            WarpageMeasure.AllowanceTables.Add(allowanceTable);
        }
        [RelayCommand(CanExecute = nameof(CanExecute))]
        public void DeleteAllowanceData(AllowanceTable? data)
        {
            if (data == null) return;
            MessageBoxResult result = MessageBox.Show("确定要删除当前容差范围吗？", "确认", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                LogService.Info($"DeleteAllowanceData:{data.LowerLimit}-{data.UpperLimit}", ModuleName);
                WarpageMeasure!.AllowanceTables.Remove(data);
            }
            else
            {
                return;
            }
        }
        #endregion

        private bool CanExecute()
        {
            return IsEnable;
        }

        public void LoadedView(object sender, RoutedEventArgs e)
        {
            
        }
    }

}
