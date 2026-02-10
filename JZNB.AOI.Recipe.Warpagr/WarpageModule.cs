using JZNB.AOI.Controls.ViewModels.EFEM;
using JZNB.AOI.Controls.ViewModels.Map;
using JZNB.AOI.Controls.Views.User;
using JZNB.AOI.Model.RecipeModel;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Warpage.ViewModel;
using JZNB.AOI.Recipe.Warpage.Views;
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

            NavService.Container.AddSingleton<WarpageMeasureEvent>();
            NavService.Container.AddSingleton<WarpageMeasureEditView>(); 
            NavService.Container.AddSingleton<WarpageMeasureEditViewModel>();
            NavService.Container.AddSingleton<WarpageViewModel>();
        }

        private static void Initialize()
        {
            //初始化
        }
    }
}
