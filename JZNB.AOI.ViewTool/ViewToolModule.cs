using JZNB.AOI.NavContainer;
using JZNB.AOI.ViewTool.View;
using JZNB.AOI.ViewTool.ViewModel;
using Microsoft.Extensions.DependencyInjection;

namespace JZNB.AOI.ViewTool
{
    public class ViewToolModule
    {
        public static void RegisterModule()
        {
            Register();
            Initialize();
        }

        private static void Register()
        {
            NavService.Container.AddTransient<SetModelFindArgDialog>();
            NavService.Container.AddTransient<SetModelFindArgDialogModel>();
            NavService.Container.AddTransient<TextEditView>();
            NavService.Container.AddTransient<TextEditViewModel>();
            NavService.Container.AddTransient<EnumEditView>();
            NavService.Container.AddTransient<EnumEditViewModel>();
            NavService.Container.AddTransient<ListSelectEditView>();
            NavService.Container.AddTransient<ListSelectEditViewModel>();
        }

        private static void Initialize()
        {
            //初始化
        }
    }
}
