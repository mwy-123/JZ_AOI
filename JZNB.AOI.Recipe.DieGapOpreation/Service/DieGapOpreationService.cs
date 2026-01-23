using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.DieGapOpreation.ViewModel;
using JZNB.AOI.Service.Camera;
using JZNB.AOI.Service.Motion;
using JZNB.AOI.Service.Sensor;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.DieGapOpreation.Service
{
    public class DieGapOpreationService
    {
        private readonly ICameraService? _cameraService;
        private readonly IMotionService? _motionService;
        private readonly IHeightMeasureSensorService? _heightMeasureSensorService;

        private readonly MeasureRecipe _recipe;

        public DieGapOpreationService(MeasureRecipe recipe)
        {
            _recipe = recipe ?? throw new ArgumentNullException(nameof(recipe));

            _cameraService = NavService.Services?.GetService<ICameraService>();
            _motionService = NavService.Services?.GetService<IMotionService>();
            _heightMeasureSensorService = NavService.Services?.GetService<IHeightMeasureSensorService>();
        }

        /// <summary>
        /// 按 DieShift 模块方式提供的运行入口：直接跑完整 DieGap 流程
        /// </summary>
        public Task<DieGapRunResponse> RunDieGapAsync(
            DieGapRunRequest? request = null,
            CancellationToken cancellationToken = default)
        {
            // 目前 DieGap 的完整流程实现位于 DieGapOpreationEditViewModel 内，故这里做薄封装调用
            var vm = new DieGapOpreationEditViewModel();
            vm.LoadRecipeData(recipeModule: null!, recipe: _recipe);

            // 注意：如果主流程要求“无UI”，这里不依赖 ImageDisplayService，RunDieGapFullFlowAsync 也不需要它
            // 若需要相机采图：确保已配置 SelectedCamera 与 Sites(Capture/Height)
            // 这里保留外部配置能力，不强行在服务层写死点位来源
            return vm.RunDieGapFullFlowAsync(request, cancellationToken);
        }
    }
}
