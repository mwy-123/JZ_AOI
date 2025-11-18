
using Microsoft.Extensions.DependencyInjection;

namespace JZNB.AOI.NavContainer
{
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
