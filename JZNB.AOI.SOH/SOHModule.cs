
using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.SOH.ViewModel;
using JZNB.AOI.Recipe.SOH.Views;
using Microsoft.Extensions.DependencyInjection;

namespace JZNB.AOI.Recipe.SOH
{
    public class SOHModule
    {
        public static void RegisterModule()
        {
            Register();
            Initialize();
        }

        private static void Register()
        {
            NavService.Container.AddTransient<SOHEditView>();
            NavService.Container.AddTransient<SOHEditViewModel>();
        }

        private static void Initialize()
        {
            //≥ı ºªØ
        }
    }

}
