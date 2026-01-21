using JZNB.AOI.Model.RecipeModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Recipe.Crack
{
    public class CrackService
    {
        public MeasureRecipe Recipe{ get; set; }
        public CrackService() { }
        public CrackService(MeasureRecipe recipe)
        {
            Recipe = recipe;
        }

        public bool RunCrack()
        {
            return true;
        }


        public bool Run(MeasureRecipe recipe)
        {
            return true;
        }

    }
}
