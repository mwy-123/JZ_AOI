using JZNB.AOI.Controls.ViewModels.Map;
using JZNB.AOI.Controls.ViewModels.Map.HeatMapAndDotMap;
using JZNB.AOI.Controls.ViewModels.TTV;
using JZNB.AOI.Controls.Views.Map.HeatMapAndDotMap;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.TTV.ViewModel;
using JZNB.AOI.Recipe.TTV.Views;
using JZNB.AOI.Recipe.Warpage.ViewModel;
using Microsoft.Extensions.DependencyInjection;

namespace JZNB.AOI.Recipe.TTV
{
    public  class TTVModule
    {
        public static void RegisterModule()
        {
            Register();
            Initialize();
        }

        private static void Register()
        {
            NavService.Container.AddSingleton<TTVMapViewModel>();
            NavService.Container.AddKeyedSingleton<HeatMapViewModel>("TTV");
            NavService.Container.AddKeyedSingleton<HeatMapUC>("TTV");
            NavService.Container.AddKeyedSingleton<DotMapViewModel>("TTV");
            NavService.Container.AddTransient<TTVMeasureEditViewModel>();
            NavService.Container.AddTransient<TTVMeasureEditView>();
        }

        private static void Initialize()
        {
            //初始化
        }
    }
}
