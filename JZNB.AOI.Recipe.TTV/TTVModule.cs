using JZNB.AOI.Controls.ViewModels.HeatMap;
using JZNB.AOI.Controls.ViewModels.Map;
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.TTV.ViewModel;
using JZNB.AOI.Recipe.TTV.Views;
using JZNB.AOI.Recipe.Warpage.ViewModel;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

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
            NavService.Container.AddSingleton<TTVMapView>();
            //NavService.Container.AddSingleton<TTVMapViewModel>();
            NavService.Container.AddKeyedSingleton<HeatMapViewModel>("TTV");
            NavService.Container.AddSingleton<TTVMeasureEditViewModel>();
            NavService.Container.AddSingleton<TTVMeasureEditView>();
        }

        private static void Initialize()
        {
            //初始化
        }
    }
}
