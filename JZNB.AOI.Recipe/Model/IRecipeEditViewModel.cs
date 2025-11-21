using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace JZNB.AOI.Recipe.Model
{
    internal interface  IRecipeEditViewModel
    {
        public void LoadRecipeData(RecipeModuleBase recipeModule);
        public bool SaveRecipeData();
        public bool RunTeach();

        public void UnLoadedView(object sender, RoutedEventArgs e);
    }
}
