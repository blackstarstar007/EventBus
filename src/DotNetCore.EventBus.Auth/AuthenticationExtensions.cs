using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace DotNetCore.EventBus.Auth
{
    /// <summary>
    /// 认证服务注册扩展
    /// </summary>
    public static class AuthenticationExtensions
    {
        /// <summary>
        /// 启用 HTTP Basic 认证，并默认要求所有访问都需要登录
        /// </summary>
        public static IServiceCollection AddEventBusBasicAuthentication(this IServiceCollection services)
        {
            services.AddAuthentication(BasicAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, BasicAuthenticationHandler>(
                    BasicAuthenticationHandler.SchemeName, _ => { });

            services.AddAuthorization(options =>
            {
                options.FallbackPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
            });

            return services;
        }
    }
}
