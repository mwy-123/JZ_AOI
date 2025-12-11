using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.ViewModel;
using JZNB.AOI.Recipe.Views;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
            NavService.Container.AddSingleton<SelectRecipeTreeViewModel>();
            NavService.Container.AddSingleton<SelectRecipeTreeView>();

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
            NavService.Container.AddTransient<DieShiftEditView>();
            NavService.Container.AddTransient<DieShiftEditViewModel>();
        }

        private static void Initialize()
        {
            //初始化
        }
    }
}
