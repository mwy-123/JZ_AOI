using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.HeatMap;
using JZNB.AOI.Controls.ViewModels.Map;
using JZNB.AOI.Controls.Views.HeatMap;
using JZNB.AOI.Controls.Views.Map.Warpage;
using JZNB.AOI.Controls.Views.User;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Warpage.ViewModel;
using JZNB.AOI.Recipe.Warpage.Views;
using JZNB.AOI.Service.EAP;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
            NavService.Container.AddSingleton<WarpageMapViewModel>();
            NavService.Container.AddKeyedSingleton<HeatMapViewModel>("Warpage");
            NavService.Container.AddKeyedSingleton<HeatMapUC>("Warpage");
            NavService.Container.AddKeyedSingleton<TTVMapViewModel>("Warpage");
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
