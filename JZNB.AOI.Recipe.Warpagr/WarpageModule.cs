using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Map;
using JZNB.AOI.Controls.ViewModels.Map.HeatMapAndDotMap;
using JZNB.AOI.Controls.ViewModels.Warpage;
using JZNB.AOI.Controls.Views.Map.HeatMapAndDotMap;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Warpage.ViewModel;
using JZNB.AOI.Recipe.Warpage.Views;
using JZNB.AOI.Service.EAP;
using Microsoft.Extensions.DependencyInjection;

namespace JZNB.AOI.Recipe.Warpage
{
    public class WarpageModule
    {
        public static void RegisterModule()
        {
            Register();
            Initialize();
        }

        private static void Register()
        {
            NavService.Container.AddSingleton<WaferImageViewModel>();
            NavService.Container.AddKeyedSingleton<HeatMapViewModel>("Warpage");
            NavService.Container.AddKeyedSingleton<HeatMapUC>("Warpage");
            NavService.Container.AddKeyedSingleton<DotMapViewModel>("Warpage");
            NavService.Container.AddTransient<WarpageMeasureEditView>();
            NavService.Container.AddTransient<WarpageMeasureEditViewModel>();
            NavService.Container.AddSingleton<WarpageViewModel>();
        }

        private static void Initialize()
        {
            //初始化
        }
    }
}
