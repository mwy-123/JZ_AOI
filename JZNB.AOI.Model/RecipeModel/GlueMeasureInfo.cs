using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel
{
    public class GlueMeasureInfo : RecipeModuleBase
    {
        public GlueMeasureInfo()
        {
            Name = "Glue";
            DisplayName = "Glue";
        }
        public override bool Cancel()
        {
            return true;
        }

        public override bool Run(MeasureRecipe recipe)
        {
            return true;
        }
    }
}
