using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.DieShiftModule.Views;
using JZNB.AOI.Recipe.DieShiftModule.ViewModel;
using Microsoft.Extensions.DependencyInjection;

namespace JZNB.AOI.Recipe.DieShiftModule
{
    public class DieShiftModule 
    {
        public static void RegisterModule()
        {
            Register();
            Initialize();
        }

        private static void Register()
        {
            NavService.Container.AddTransient<DieShiftEditView>();
            NavService.Container.AddTransient<DieShiftEditViewModel>();
        }

        private static void Initialize()
        {
            //≥ı ºªØ
        }
    }

}
