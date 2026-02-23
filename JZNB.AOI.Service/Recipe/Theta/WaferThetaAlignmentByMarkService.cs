using JZNB.AOI.Common;
using JZNB.AOI.Globals;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Recipe;
using JZNB.AOI.Service.VisionService;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;


namespace JZNB.AOI.Service.Recipe.Theta
{
    public class WaferThetaAlignmentByMarkService : IRecipeService
    {
        public string ModuleName { get; set; } = "ThetaService";


        ICameraService? _cameraService;
        IMotionService? _motionService;

        MeasureRecipe? _recipe;
        WaferThetaAlignmentByMark? _alignmentArgs;
        public WaferThetaAlignmentByMarkService()
        {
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


            _recipe = recipe;
            _alignmentArgs = _recipe.WaferThetaAlignmentByMark;




            var firstPos = SynthesisService.GetMarkStagePosition(_alignmentArgs.FirstMark);
            if(firstPos == null)
            {
                LogService.Instance.Error("找不到Mark点！", "WaferOffsetAlignmentByMark");
                return false;
            }
            var secondPos = SynthesisService.GetMarkStagePosition(_alignmentArgs.SecondMark);
            if (secondPos == null)
            {
                LogService.Instance.Error("找不到Mark点！", "WaferOffsetAlignmentByMark");
                return false;
            }
            double delAngle = HalconService.CalculateAngleRadians2PI(firstPos, secondPos);

            var targetAngle = _motionService.AxisR.GetPosition() + delAngle;
            _motionService.AxisR.MoveAbsolute(delAngle);
            if(_alignmentArgs.IsCheckAngle)
            {

            }
            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;
        }
    }
}
