
using Microsoft.Extensions.DependencyInjection;

namespace JZNB.AOI.NavContainer
{
    /// <summary>
    /// µ¼º½·þÎñ
    /// </summary>
    public class NavService
    {
        public static IServiceProvider? Services;

        public static ServiceCollection Container = new ServiceCollection();

        public static void Build()
        {
            Services = Container.BuildServiceProvider();
        }
    }

}
