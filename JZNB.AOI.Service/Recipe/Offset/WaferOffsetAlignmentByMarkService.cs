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


namespace JZNB.AOI.Service.Recipe.Offset
{
    public class WaferOffsetAlignmentByMarkService:IRecipeService
    {
        public string ModuleName { get; set; } = "OffseService";

        ICameraService _cameraService;
        IMotionService _motionService;

        MeasureRecipe _recipe;
        WaferOffsetAlignmentByMark _alignmentArgs;
        public WaferOffsetAlignmentByMarkService()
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
            _alignmentArgs = _recipe.WaferOffsetAlignmentByMark;

            var offset = new Position2D();
            var offsetMark = _alignmentArgs.OffsetMarks.Where(x => x.IsCheckMark == false).FirstOrDefault();
            if (offsetMark == null)
            { 
                LogService.Instance.Error("未找偏移量校正的Mark点", "WaferOffsetAlignmentByMark");
                return false;
            }
            var offsetPos = SynthesisService.GetMarkStagePosition(offsetMark);
            if(offsetPos == null)
            {
                LogService.Instance.Error("未找到偏移量校正的Mark点位置", "WaferOffsetAlignmentByMark");
                return false;
            }
            else
            {
                offset.X = offsetPos.X - offsetMark.StagePosition.X;
                offset.Y = offsetPos.Y - offsetMark.StagePosition.Y;
                if(Math.Abs(offset.X) > _alignmentArgs.OffsetRange.X || Math.Abs(offset.Y) > _alignmentArgs.OffsetRange.Y)
                {
                    LogService.Instance.Error("偏移量过大超出范围！", "WaferOffsetAlignmentByMark");
                    return false;
                }
            }

            if(_alignmentArgs.IsCheckOffset)
            {
                foreach(var mark in _alignmentArgs.OffsetMarks)
                {
                    var pos = SynthesisService.GetMarkStagePosition(mark);
                    if(pos == null)
                    {
                        LogService.Instance.Error("未找到校准的Mark点位置", "WaferOffsetAlignmentByMark");
                        return false;
                    }
                    else
                    {
                        var markOffset = new Position2D();
                        markOffset.X = pos.X - mark.StagePosition.X;
                        markOffset.Y = pos.Y - mark.StagePosition.Y;
                        if (Math.Abs(markOffset.X) > _alignmentArgs.OffsetRange.X || Math.Abs(markOffset.Y) > _alignmentArgs.OffsetRange.Y)
                        {
                            LogService.Instance.Error("偏移量检查点偏移过大超出范围！", "WaferOffsetAlignmentByMark");
                            return false;
                        }
                    }
                }
            }

            _alignmentArgs.NowWaferOffset.X = offset.X;
            _alignmentArgs.NowWaferOffset.Y = offset.Y;

            str = Utils.TryFindResource("EndStr", "End");
            LogService.Instance.Info($"{MethodBase.GetCurrentMethod()?.Name} {str}", ModuleName);
            return true;

        }
    }
}
