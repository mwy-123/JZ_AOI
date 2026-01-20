using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.DieGapOpreation.ViewModel;
using JZNB.AOI.Recipe.DieGapOpreation.Views;
using Microsoft.Extensions.DependencyInjection;
namespace JZNB.AOI.Recipe.DieGapOpreation
{
    
    public class DieGapOpreationModule
    {
        public static void RegisterModule()
        {
            Register();
            Initialize();
        }

        private static void Register()
        {
            NavService.Container.AddTransient<DieGapOpreationEditView>();
            NavService.Container.AddTransient<DieGapOpreationEditViewModel>();
        }

        private static void Initialize()
        {
            //初始化
        }
    }
}
