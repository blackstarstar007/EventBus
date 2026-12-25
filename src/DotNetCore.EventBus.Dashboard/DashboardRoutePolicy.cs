using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Matching;

namespace DotNetCore.EventBus
{
    /// <summary>
    /// 记录管理后台运行时路径前缀
    /// </summary>
    internal sealed class DashboardPathState
    {
        /// <summary>
        /// 规范化后的路径前缀
        /// </summary>
        public string PathBase { get; set; } = string.Empty;
    }

    /// <summary>
    /// 仅允许管理后台控制器在配置的路径前缀下匹配，避免与宿主控制器冲突
    /// </summary>
    internal sealed class DashboardRoutePolicy : MatcherPolicy, IEndpointSelectorPolicy
    {
        private readonly DashboardPathState _state;

        /// <summary>
        /// 构造函数
        /// </summary>
        public DashboardRoutePolicy(DashboardPathState state)
        {
            _state = state;
        }

        /// <inheritdoc />
        public override int Order => 0;

        /// <inheritdoc />
        public bool AppliesToEndpoints(IReadOnlyList<Endpoint> endpoints)
        {
            return endpoints.Any(x => x.Metadata.GetMetadata<ControllerActionDescriptor>() != null);
        }

        /// <inheritdoc />
        public Task ApplyAsync(HttpContext httpContext, CandidateSet candidates)
        {
            var pathBase = _state.PathBase;
            if (string.IsNullOrEmpty(pathBase))
            {
                return Task.CompletedTask;
            }

            var requestPathBase = httpContext.Request.PathBase.Value ?? string.Empty;
            var isDashboardRequest = string.Equals(requestPathBase, pathBase, StringComparison.OrdinalIgnoreCase);
            var dashboardAssembly = typeof(DashboardRoutePolicy).Assembly;

            for (var i = 0; i < candidates.Count; i++)
            {
                if (!candidates.IsValidCandidate(i))
                {
                    continue;
                }

                var descriptor = candidates[i].Endpoint.Metadata.GetMetadata<ControllerActionDescriptor>();
                if (descriptor == null)
                {
                    continue;
                }

                var isDashboardEndpoint = descriptor.ControllerTypeInfo.Assembly == dashboardAssembly;
                if (isDashboardEndpoint && !isDashboardRequest)
                {
                    candidates.SetValidity(i, false);
                }
                else if (!isDashboardEndpoint && isDashboardRequest)
                {
                    candidates.SetValidity(i, false);
                }
            }

            return Task.CompletedTask;
        }
    }
}
