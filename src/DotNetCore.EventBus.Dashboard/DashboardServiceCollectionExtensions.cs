using DotNetCore.EventBus.Dashboard.Handler;
using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DotNetCore.EventBus
{
    /// <summary>
    /// 事件总线管理后台服务注册扩展
    /// </summary>
    public static class DashboardServiceCollectionExtensions
    {
        /// <summary>
        /// 注册事件总线管理后台所需的 MVC、Razor 视图与页面处理器
        /// </summary>
        /// <param name="services">服务集合</param>
        /// <param name="configuration">应用配置</param>
        /// <returns>服务集合</returns>
        public static IServiceCollection AddEventBusDashboard(this IServiceCollection services, IConfiguration configuration)
        {
            var assembly = typeof(DashboardServiceCollectionExtensions).Assembly;
            var mvcBuilder = services.AddControllersWithViews();
            var assemblyName = assembly.GetName().Name;
            var partManager = mvcBuilder.PartManager;

            if (!partManager.ApplicationParts.Any(x => x.Name == assemblyName))
            {
                mvcBuilder.AddApplicationPart(assembly);
            }

            if (!partManager.ApplicationParts
                .OfType<CompiledRazorAssemblyPart>()
                .Any(x => x.Name == assemblyName))
            {
                partManager.ApplicationParts.Add(new CompiledRazorAssemblyPart(assembly));
            }

            services.AddExceptionHandler<BusinessExceptionHandler>();
            services.Configure<AuthOptions>(configuration.GetSection(AuthOptions.SectionName));
            services.Configure<DashboardOptions>(configuration.GetSection(AuthOptions.SectionName));
            services.AddSingleton<DashboardPathState>();
            services.AddSingleton<MatcherPolicy, DashboardRoutePolicy>();
            return services;
        }
    }
}
