using CommunityToolkit.Mvvm.ComponentModel;
using JZ.AOI.Common;
using JZNB.AOI.Common;
using JZNB.AOI.Model.Turret;
using JZNB.AOI.ViewTool.RecipeTool;
using System.Windows;
using JZNB.AOI.Model.RecipeModel;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferInfoEditViewModel:ViewModelBase,IRecipeEditViewModel
    {
        private WaferInfo _waferInfo;
        private MeasureRecipe _currentRecipe;

        [ObservableProperty]
        private WaferSize _waferSize;

        [ObservableProperty]
        private LensConfig _selectedLens;

        [ObservableProperty]
        private FiducialType _fiducialType;

        [ObservableProperty]
        private uint _cycleCount;

        [ObservableProperty]
        private RectSize _dieSize;

        [ObservableProperty]
        private double loadWaferAngle;

        [ObservableProperty]
        private double _dieStep;

        [ObservableProperty]
        private double _waferRowCount = 0;

        [ObservableProperty]
        private double _waferColCount = 0;

        [ObservableProperty]
        private int _dieCount = 1;

        public event Action<MeasureRecipe> SaveRecipeDataEvent;
        
        public WaferInfoEditViewModel()
        {
            Title = "Wafer Info Edit ViewModel";
       
            Init();
        }

        private void Init()
        {
      
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _waferInfo = recipeModule as WaferInfo;
            if (_waferInfo == null || recipe == null)
                return;

            if(recipe.WaferInfo == _waferInfo)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("WaferInfoEditViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
            WaferSize = _waferInfo.WaferSize;
            FiducialType = _waferInfo.FiducialType;
            CycleCount = _waferInfo.CycleCount;
            DieSize = _waferInfo.DieSize;
            DieStep = _waferInfo.DieStep;
            WaferRowCount = _waferInfo.WaferRowCount;
            WaferColCount = _waferInfo.WaferColCount;
            LoadWaferAngle = _waferInfo.LoadWaferAngle;
            DieCount = _waferInfo.DieCount;
        }

        public bool SaveRecipeData()
        {
            try
            {
                _waferInfo.WaferSize = WaferSize;
                _waferInfo.FiducialType = FiducialType;
                _waferInfo.CycleCount = CycleCount;
                _waferInfo.LoadWaferAngle = LoadWaferAngle;
                _waferInfo.DieCount = DieCount;

            }
            catch (Exception ex)
            {
                LogService.Error("WaferInfoEditViewModel SaveRecipeData Error:" + ex.ToString());
                return false;
            }
            if(_currentRecipe==null)
            {
                LogService.Error("WaferInfoEditViewModel SaveRecipeData Error: current recipe is null");
                return false;
            }
            SaveRecipeDataEvent?.Invoke(_currentRecipe);
            return true;
        }

        public bool RunTeach()
        {
            return true;
        }
        public bool CancelTeach()
        {
            return true;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            //当页面被卸载时保存recipe数据
            SaveRecipeData();
        }
        public void LoadedView(object sender, RoutedEventArgs e)
        {

        }

    }
}
