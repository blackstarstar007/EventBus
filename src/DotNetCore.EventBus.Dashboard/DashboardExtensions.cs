using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DotNetCore.EventBus
{
    /// <summary>
    /// 事件总线管理后台中间件扩展
    /// </summary>
    public static class DashboardApplicationBuilderExtensions
    {
        /// <summary>
        /// 启用事件总线管理后台页面，可按配置挂载到指定路径前缀
        /// </summary>
        /// <param name="app">应用管道</param>
        /// <param name="configure">管理后台配置</param>
        /// <returns>应用管道</returns>
        public static IApplicationBuilder UseDashboard(this IApplicationBuilder app, Action<DashboardOptions>? configure = null)
        {
            var configuredOptions = app.ApplicationServices.GetService<IOptions<DashboardOptions>>()?.Value;
            var options = new DashboardOptions
            {
                PathMatch = configuredOptions?.PathMatch ?? new DashboardOptions().PathMatch
            };
            configure?.Invoke(options);
            var pathBase = NormalizePathBase(options.PathMatch);

            var state = app.ApplicationServices.GetService<DashboardPathState>();
            if (state != null)
            {
                state.PathBase = pathBase;
            }

            EnsureApplicationParts(app.ApplicationServices);

            if (!string.IsNullOrEmpty(pathBase))
            {
                app.Use(async (context, next) =>
                {
                    var path = context.Request.Path.Value ?? string.Empty;
                    if (string.Equals(path, pathBase, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(path, pathBase + "/", StringComparison.OrdinalIgnoreCase))
                    {
                        var query = context.Request.QueryString.Value ?? string.Empty;
                        context.Response.Redirect(pathBase + "/Home/Index" + query);
                        return;
                    }
                    await next();
                });
                app.UsePathBase(pathBase);
            }

            app.UseStaticFiles();

            if (app is IEndpointRouteBuilder endpoints)
            {
                endpoints.MapControllers();
            }

            return app;
        }

        private static string NormalizePathBase(string? pathMatch)
        {
            if (string.IsNullOrWhiteSpace(pathMatch))
            {
                return string.Empty;
            }

            var path = pathMatch.Trim();
            if (path == "/")
            {
                return string.Empty;
            }

            if (!path.StartsWith('/'))
            {
                path = "/" + path;
            }

            return path.TrimEnd('/');
        }

        private static void EnsureApplicationParts(IServiceProvider services)
        {
            var partManager = services.GetService<ApplicationPartManager>();
            if (partManager == null)
            {
                return;
            }

            var assembly = typeof(DashboardApplicationBuilderExtensions).Assembly;
            var assemblyName = assembly.GetName().Name;
            if (!partManager.ApplicationParts.Any(x => x.Name == assemblyName))
            {
                partManager.ApplicationParts.Add(new AssemblyPart(assembly));
            }

            if (!partManager.ApplicationParts
                .OfType<CompiledRazorAssemblyPart>()
                .Any(x => x.Name == assemblyName))
            {
                partManager.ApplicationParts.Add(new CompiledRazorAssemblyPart(assembly));
            }
        }
    }
}
