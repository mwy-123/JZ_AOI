using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.ViewModel;
using JZNB.AOI.Recipe.Views;
using Microsoft.Extensions.DependencyInjection;


namespace JZNB.AOI.Recipe
{
    public class RecipeModule
    {
        public static void RegisterModule()
        {
            Register();
            Initialize();
        }

        private static void Register()
        {
            //注册视图模型
            NavService.Container.AddSingleton<RecipeMainUCViewModel>();

            NavService.Container.AddTransient<AddRecipeDialog>();
            NavService.Container.AddTransient<AddRecipeDialogModel>();
            NavService.Container.AddTransient<WaferInfoEditView>();
            NavService.Container.AddTransient<WaferInfoEditViewModel>();
            NavService.Container.AddTransient<WaferThetaAlignmentByMarkEditView>();
            NavService.Container.AddTransient<WaferThetaAlignmentByMarkEditViewModel>();
            NavService.Container.AddTransient<WaferOffsetAlignmentByMarkEditView>();
            NavService.Container.AddTransient<WaferOffsetAlignmentByMarkEditViewModel>();
            NavService.Container.AddTransient<WaferMapInfoEditView>();
            NavService.Container.AddTransient<WaferMapInfoEditViewModel>();
            NavService.Container.AddTransient<WaferUnitInfoEditView>();
            NavService.Container.AddTransient<WaferUnitInfoEditViewModel>();
            NavService.Container.AddTransient<HeightMeasureInfoEditView>();
            NavService.Container.AddTransient<HeightMeasureInfoEditViewModel>();
            NavService.Container.AddTransient<RepositionEditView>();
            NavService.Container.AddTransient<RepositionEditViewModel>();
        }

        private static void Initialize()
        {
            //初始化
        }
    }
}
