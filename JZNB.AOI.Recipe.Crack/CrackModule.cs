using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.Crack.ViewModel;
using JZNB.AOI.Recipe.Crack.Views;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe.Crack
{
    public class CrackModule
    {
        public static void RegisterModule()
        {
            Register();
            Initialize();
        }

        private static void Register()
        {
            NavService.Container.AddSingleton<CrackEditView>();
            NavService.Container.AddSingleton<CrackEditViewModel>();
        }

        private static void Initialize()
        {
            //初始化
        }
    }
}
