using JZNB.AOI.Model.RecipeModel;
using System.Windows;

namespace JZNB.AOI.ViewTool.RecipeTool
{
    public interface  IRecipeEditViewModel
    {
        public event Action<MeasureRecipe> SaveRecipeDataEvent;
        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe);
        public bool SaveRecipeData();
        public bool RunTeach();
        public bool CancelTeach();

        public void UnLoadedView(object sender, RoutedEventArgs e);
        public void LoadedView(object sender, RoutedEventArgs e);
    }
}
