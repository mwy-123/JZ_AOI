using JZNB.AOI.Model.RecipeModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Measure
{
    public interface IMeasureService
    {
        bool RunMeasure(MeasureRecipe recipe);
    }
}
