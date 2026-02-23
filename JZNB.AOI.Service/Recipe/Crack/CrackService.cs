using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.RecipeModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Service.Recipe.Crack
{
    public class CrackService:IRecipeService
    {
        public string ModuleName { get; set; } = "CrackService";
        public MeasureRecipe? Recipe{ get; set; }
        public CrackService() { }    
        public bool Run(MeasureRecipe recipe, CancellationTokenSource cts)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            //脱机时候调试用
            if (GlobalData.Simulation)
            {
                return true;
            }

            Recipe = recipe;

            Recipe.WarpageMeasure.Run(recipe);


            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
            return true;
        }

    }
}
