using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Model.RecipeModel
{
    public class DieGapOpreation : RecipeModuleBase
    {

        public DieGapOpreation ()
        {
            Name = "DieGapOpreation";
            DisplayName = "Die Gap Opreation";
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
