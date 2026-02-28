using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.Model.RecipeModel.Crack.VMConfig;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using Microsoft.Extensions.DependencyInjection;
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
        private MeasureRecipe Recipe{ get; set; }

        private CrackInfo CrackInfo { get; set; }

        IHeightMeasureSensorService _heightMeasureSensorService;
        ICameraService _cameraService;
        IMotionService _motionService;


        private DateTime newJobTime;

        string timeStr;

        public CrackService()
        {
            _heightMeasureSensorService = NavService.Services.GetService<IHeightMeasureSensorService>();
            _cameraService = NavService.Services?.GetService<ICameraService>();
            _motionService = NavService.Services?.GetService<IMotionService>();
        }    
        public bool Run(MeasureRecipe recipe, CancellationTokenSource cts)
        {
            var str = Utils.TryFindResource("StartStr", "Start");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name}:{str}", ModuleName);
            //脱机时候调试用
            if (GlobalData.Simulation)
            {
                return true;
            }


            if (recipe == null || recipe.CrackInfo == null)
            {
                LogService.Instance.Error("CrackService:Run:recipe or Crack is null", ModuleName);
                return false;
            }

            Recipe = recipe;
            CrackInfo = recipe.CrackInfo;


            newJobTime = DateTime.Now;
            timeStr = newJobTime.ToString("yy_MM_dd_HH_mm_ss");

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}",ModuleName);
            return true;
        }

    }
}
