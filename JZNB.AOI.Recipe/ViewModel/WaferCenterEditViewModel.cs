using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JZNB.AOI.Common;
using JZNB.AOI.ViewTool.RecipeTool;
using JZNB.AOI.Service.Camera;
using System.Collections.ObjectModel;
using JZNB.AOI.Model.RecipeModel;
using System.Windows;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferCenterEditViewModel : ViewModelBase,IRecipeEditViewModel
    {
        private WaferCenter _waferCenter;
        private MeasureRecipe _currentRecipe;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;

        [ObservableProperty]
        private ObservableCollection<Position> _arcPositions = new ObservableCollection<Position>();

        [ObservableProperty]
        private Position _selectedArcPosition;

        private CameraService _cameraService;
        public WaferCenterEditViewModel()
        {
            Title = "Wafer Center Edit ViewModel";
       
            Init();
        }

        [RelayCommand]
        private void AddArcPoition()
        {

        }
        [RelayCommand]
        private void DeleteArcPoition()
        {

        }
        [RelayCommand]
        private void MoveArcPoition()
        {

        }

        [RelayCommand]
        private void TestFind()
        {

        }

        [RelayCommand]
        private void MoveToWaferCenter()
        {

        }

        private void Init()
        {
      
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _waferCenter = recipeModule as WaferCenter;
            if (_waferCenter == null || recipe == null)
                return;

           /* if(recipe.WaferCenter == _waferCenter)
            {
                _currentRecipe = recipe;
            }
            else
            {
                //LogService.Error("WaferInfoEditViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }*/

        }

        public bool SaveRecipeData()
        {
            try
            {
               
            }
            catch (Exception ex)
            {
                //LogService.Error("WaferInfoEditViewModel SaveRecipeData Error:" + ex.ToString());
                return false;
            }
            if(_currentRecipe==null)
            {
                //LogService.Error("WaferInfoEditViewModel SaveRecipeData Error: current recipe is null");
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
