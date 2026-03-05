using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.Controls.ViewModels.Map.HeatMapAndDotMap;
using JZNB.AOI.Controls.ViewModels.TTV;
using JZNB.AOI.Controls.ViewModels.Warpage;
using JZNB.AOI.Controls.Views.Warpage;
using JZNB.AOI.Model;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.WarpageAndTTV;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Recipe;
using JZNB.AOI.Service.Sensor;
using JZNB.AOI.ViewTool.RecipeTool;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Windows;

namespace JZNB.AOI.Recipe.TTV.ViewModel
{
    public partial class TTVMeasureEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
       
        private string ModuleName { get; set; } = "WarpageMeasureEditViewModel";

        public event Action<MeasureRecipe>? SaveRecipeDataEvent;
        [ObservableProperty]
        private bool isEnable = true;
       
        /// <summary>
        /// 当前测量值
        /// </summary>
        [ObservableProperty]
        private double measureCurrentValue;
        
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
        /// 选中的行
        /// </summary>
        [ObservableProperty]
        private CircleInfo? selectedRow;
       
        [ObservableProperty]
        private TTVMeasure? _TTVMeasureData;

        private Position2D circleCenter = new Position2D(150, 150);
        private double circleRadius = 150;
        private List<TTVMeasureLoopData> needLoopData = new();

        #region 服务
        IRecipeService? recipeService;
        HeatMapViewModel? heatMapViewModel;
        TTVMapViewModel? ttvMapViewModel;
        #endregion


        public TTVMeasureEditViewModel()
        {
            Title = "TTV Measure";
            this.TTVMeasureData = new TTVMeasure();
            
            this.heatMapViewModel = NavService.Services?.GetKeyedService<HeatMapViewModel>("TTV");
            this.recipeService = NavService.Services!.GetRequiredKeyedService<IRecipeService>("TTV");
            this.ttvMapViewModel = NavService.Services!.GetRequiredService<TTVMapViewModel>();

        }

        public bool CancelTeach()
        {
            return true;
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            if (CurrentRecipe != null && recipe.RecipeName == CurrentRecipe.RecipeName)
                return;

            CurrentRecipe = recipe;
            this.TTVMeasureData = CurrentRecipe.TTVMeasure;
            //加载数据到界面
            TTVMapInitialize();
            return;
        }

        public bool RunTeach()
        {
            bool result = false;
            result = recipeService!.Run(CurrentRecipe, new CancellationTokenSource());
            CalculateMeasureData();
            return true;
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
                TTVMeasureData!.IsEnable = true;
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
        public void LoadedView(object sender, RoutedEventArgs e)
        {

        }
        #region RelayCommand
        [RelayCommand]
        private void AddLoop()
        {
            //TTVMeasureLoopData ttvMeasureLoopData = new TTVMeasureLoopData
            //{
            //    Index = this.TTVMeasureData!.MeasureLoopData.Count + 1,
            //    XAxisPosition = 0.0,
            //    AngleSpace = 0.0,
            //};
            //this.TTVMeasure!.MeasureLoopData.Add(ttvMeasureLoopData);
        }

        [RelayCommand]
        private void DeleteLoop()
        {
            //if (SelectedRow != null)
            //{
            //    this.TTVMeasure!.MeasureLoopData.Remove(SelectedRow);
            //}
        }
        [RelayCommand]
        private void CreatePath()
        {
            TTVMapUpdate();
        }

        #endregion


        #region 表格右键菜单

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void AddLoopData()
        {
            CircleInfo loopParam = new CircleInfo { Index = TTVMeasureData!.MeasureLoop.Count + 1, X = 0, Angle = 0 };
            TTVMeasureData.MeasureLoop.Add(loopParam);
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        private void DeleteLoopData(CircleInfo? data)
        {
            if (data == null) return;
            MessageBoxResult result = MessageBox.Show("确定要删除当前环数据吗？", "确认", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                LogService.Info($"DeleteAllowanceData,Stage_X:{data.X} Stage_R:{data.Angle}", ModuleName);
                TTVMeasureData!.MeasureLoop.Remove(data);
            }
            else
            {
                return;
            }
        }

        [RelayCommand(CanExecute = nameof(CanExecute))]
        public void AddAllowanceData()
        {
            AllowanceTable allowanceTable = new AllowanceTable { Index = TTVMeasureData!.AllowanceTables.Count + 1, LowerLimit = 0, UpperLimit = 0 };
            TTVMeasureData.AllowanceTables.Add(allowanceTable);
        }
        [RelayCommand(CanExecute = nameof(CanExecute))]
        public void DeleteAllowanceData(AllowanceTable? data)
        {
            if (data == null) return;
            MessageBoxResult result = MessageBox.Show("确定要删除当前容差范围吗？", "确认", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                LogService.Info($"DeleteAllowanceData:{data.LowerLimit}-{data.UpperLimit}", ModuleName);
                TTVMeasureData!.AllowanceTables.Remove(data);
            }
            else
            {
                return;
            }
        }
        #endregion


        #region 私有方法
        private bool CanExecute()
        {
            return IsEnable;
        }
        private void TTVMapUpdate()
        {
            //Task.Run(() => { OnTTVMapUpdate?.Invoke(); });
        }
        private void TTVMapInitialize()
        {
            //Task.Run(() => { OnTTVMapInitialize?.Invoke(); });
        }
        private void PointMapUpdate(TTVCirclePoint point)
        {
            //Task.Run(() => { OnPointMapUpdate?.Invoke(point); });
        }
        /// <summary>
        /// 获取选择的点
        /// </summary>
        private void GetSelectedPoints()
        {
            //needLoopData.Clear();
            //foreach (var datas in TTVMeasureData!.MeasureLoop)
            //{
            //    ObservableCollection<TTVCirclePoint> points = new ObservableCollection<TTVCirclePoint>();
            //    foreach (var point in datas.CirclePoint)
            //    {
            //        if (point.IsSelected)
            //        {
            //            points.Add(point);
            //        }
            //    }
            //    TTVMeasureLoopData loopData = new TTVMeasureLoopData
            //    {
            //        Index = datas.Index,
            //        XAxisPosition = datas.XAxisPosition,
            //        AngleSpace = datas.AngleSpace,
            //        CirclePoint = points
            //    };
            //    needLoopData.Add(loopData);
            //}
        }


        private void CalculateMeasureData()
        {
            MeasureMaxValue = ttvMapViewModel!.MeasureData!.Max(x => x.WarpageValue);
            MeasureMinValue = ttvMapViewModel.MeasureData!.Min(x => x.WarpageValue);
            MeasureDifferentialValue = MeasureMaxValue - MeasureMinValue;
        }
        #endregion
    }
}
