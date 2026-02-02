using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.ViewTool.RecipeTool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Recipe.SOH.ViewModel
{
    public partial class SOHEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        public event Action<MeasureRecipe>? SaveRecipeDataEvent;
        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe) => _currentRecipe = recipe;

        public bool SaveRecipeData()
        {
            if (_currentRecipe == null) return false;
            SaveRecipeDataEvent?.Invoke(_currentRecipe);
            return true;
        }
        
        public bool RunTeach() => true;
        public bool CancelTeach() => true; 

        public void UnLoadedView(object sender, System.Windows.RoutedEventArgs e) => SaveRecipeData();
    }
}
