using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.Model.RecipeModel
{
    internal class RecipeModel
    {

        private string _recipeName = string.Empty;
        private string _recipeDescription = string.Empty;
        private DateTime _createDate = DateTime.Now;
        private DateTime _updateDate = DateTime.Now;

        private WaferInfoModel _waferInfo = new WaferInfoModel();

        private static RecipeModel LoadReicipe(string filePath)
        {
            RecipeModel recipe = new RecipeModel();
            return recipe;
        }

        private static bool SaveRecipe(RecipeModel recipe, string filePath)
        {

            return true;
        }
    }
}
