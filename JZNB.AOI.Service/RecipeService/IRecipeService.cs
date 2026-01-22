using JZNB.AOI.Model.RecipeModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.RecipeService
{
    public interface IRecipeService
    {
        bool Run(MeasureRecipe recipe);
    }
}
