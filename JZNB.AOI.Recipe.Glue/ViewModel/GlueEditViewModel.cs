using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.ViewTool.RecipeTool;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Recipe.Glue.ViewModel
{
    public class GlueEditViewModel : RecipeEditViewModelBase, IRecipeEditViewModel
    {
        public event Action<MeasureRecipe>? SaveRecipeDataEvent;

        public bool CancelTeach()
        {
            return true;
        }

        public void LoadRecipeData(RecipeModuleBase recipeModule, MeasureRecipe recipe)
        {
           
        }

        public bool RunTeach()
        {
            return true;
        }

        public bool SaveRecipeData()
        {
            return true;
        }

        public void UnLoadedView(object sender, RoutedEventArgs e)
        {
            throw new NotImplementedException();
        }
    }
}
