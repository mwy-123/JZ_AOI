using CommunityToolkit.Mvvm.ComponentModel;
using JZNB.AOI.Common;
using JZNB.AOI.Recipe.Model;
using System.Windows;

namespace JZNB.AOI.Recipe.ViewModel
{
    public partial class WaferMapInfoEditViewModel:ViewModelBase,IRecipeEditViewModel
    {
        private WaferMapInfo _waferMapInfo;
        private MeasureRecipe _currentRecipe;
        public event Action<MeasureRecipe> SaveRecipeDataEvent;



        
        public WaferMapInfoEditViewModel()
        {
            Title = "Wafer Map Info Edit";
       
            Init();
        }

        private void Init()
        {
      
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
            _waferMapInfo = recipeModule as WaferMapInfo;
            if (_waferMapInfo == null || recipe == null)
                return;

            if(recipe.WaferMapInfo == _waferMapInfo)
            {
                _currentRecipe = recipe;
            }
            else
            {
                LogService.Error("WaferInfoEditViewModel LoadRecipeData Error: wafer info dose not match recipe");
                return;
            }
   
        }

        public bool SaveRecipeData()
        {
            try
            {
               
            }
            catch (Exception ex)
            {
                LogService.Error("WaferMapInfoEditViewModel SaveRecipeData Error:" + ex.ToString());
                return false;
            }
            if(_currentRecipe==null)
            {
                LogService.Error("WaferMapInfoEditViewModel SaveRecipeData Error: current recipe is null");
                return false;
            }
            SaveRecipeDataEvent?.Invoke(_currentRecipe);
            return true;
        }

        public bool RunTeach()
        {
            return true;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            //当页面被卸载时保存recipe数据
            SaveRecipeData();
        }

   
    }
}
