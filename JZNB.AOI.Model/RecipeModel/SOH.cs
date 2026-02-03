using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel
{
    public class SOH: RecipeModuleBase
    {
        public SOH()
        {
            Name = "SOH";
            DisplayName = "SOH";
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
