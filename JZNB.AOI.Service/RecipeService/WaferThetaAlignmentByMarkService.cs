using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.VisionService;
using Microsoft.Extensions.DependencyInjection;


namespace JZNB.AOI.Service.RecipeService
{
    public class WaferThetaAlignmentByMarkService
    {
        ICameraService? _cameraService;
        IMotionService? _motionService;

        MeasureRecipe? _recipe;
        WaferThetaAlignmentByMark? _alignmentArgs;
        public WaferThetaAlignmentByMarkService()
        {
            _cameraService = NavService.Services?.GetService<ICameraService>();
            _motionService = NavService.Services?.GetService<IMotionService>();
        }

        public bool Run(MeasureRecipe recipe)
        {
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
            return true;
        }
    }
}
