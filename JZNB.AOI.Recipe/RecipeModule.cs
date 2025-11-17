using JZNB.AOI.NavContainer;
using JZNB.AOI.Recipe.ViewModel;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JZNB.AOI.Recipe
{
    public class RecipeModule
    {
        public static void RegisterModule()
        {
            Register();
            Initialize();
        }

        private static void Register()
        {
            //注册视图模型
            NavService.Container.AddSingleton<RecipeMainUCViewModel>();
        }
        private static void Initialize()
        {
            //初始化
        }
    }
}
