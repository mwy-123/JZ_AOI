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
        }

        private static void Initialize()
        {
            //初始化
        }
    }
}
