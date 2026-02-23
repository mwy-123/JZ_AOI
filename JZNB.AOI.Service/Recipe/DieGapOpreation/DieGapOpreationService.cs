using JZNB.AOI.Common;
using JZNB.AOI.Logging;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Reflection;
using System.Threading;

namespace JZNB.AOI.Service.Recipe.DieGapOpreation
{
    public class DieGapOpreationService : IRecipeService
    {
        public string ModuleName { get; set; } = "DieGapOpreationService";

        private readonly IHeightMeasureSensorService? _heightMeasureSensorService;
        private readonly ICameraService? _cameraService;
        private readonly IMotionService? _motionService;

        public DieGapOpreationService()
        {
            _heightMeasureSensorService = NavService.Services?.GetService<IHeightMeasureSensorService>();
            _cameraService = NavService.Services?.GetService<ICameraService>();
            _motionService = NavService.Services?.GetService<IMotionService>();
        }

        public bool Run(MeasureRecipe recipe, CancellationTokenSource cts)
        {
            return true;
        }
    }
}
