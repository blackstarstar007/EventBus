using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DotNetCore.EventBus.Infrastructure.Options;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace DotNetCore.EventBus.Auth
{
    /// <summary>
    /// 标准 HTTP Basic 认证处理器
    /// </summary>
    public class BasicAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        /// <summary>
        /// 认证方案名称
        /// </summary>
        public const string SchemeName = "Basic";

        private readonly AuthOptions _authOptions;

        /// <summary>
        /// 创建 Basic 认证处理器
        /// </summary>
        public BasicAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            IOptions<AuthOptions> authOptions)
            : base(options, logger, encoder)
        {
            _authOptions = authOptions.Value;
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            if (!AuthenticationHeaderValue.TryParse(authHeader, out var header)
                || !string.Equals(header.Scheme, SchemeName, StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrEmpty(header.Parameter))
            {
                return Task.FromResult(AuthenticateResult.Fail("无效的 Authorization 请求头"));
            }

            string decoded;
            try
            {
                decoded = Encoding.UTF8.GetString(Convert.FromBase64String(header.Parameter));
            }
            catch (FormatException)
            {
                return Task.FromResult(AuthenticateResult.Fail("Basic 凭据不是有效的 Base64 编码"));
            }

            var separator = decoded.IndexOf(':');
            if (separator < 0)
            {
                return Task.FromResult(AuthenticateResult.Fail("Basic 凭据格式错误"));
            }

            var username = decoded[..separator];
            var password = decoded[(separator + 1)..];
            if (!ValidateCredentials(username, password))
            {
                return Task.FromResult(AuthenticateResult.Fail("用户名或密码错误"));
            }

            var displayName = string.IsNullOrWhiteSpace(_authOptions.DisplayName)
                ? username
                : _authOptions.DisplayName;
            var claims = new[]
            {
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Role, "Administrator"),
                new Claim("DisplayName", displayName),
            };
            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }

        protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.Headers["WWW-Authenticate"] = "Basic realm=\"EventBus\", charset=\"UTF-8\"";
            await base.HandleChallengeAsync(properties);
        }

        private bool ValidateCredentials(string username, string password)
        {
            if (string.IsNullOrEmpty(_authOptions.Username) || string.IsNullOrEmpty(_authOptions.Password))
            {
                return false;
            }
            if (!string.Equals(username, _authOptions.Username, StringComparison.Ordinal))
            {
                return false;
            }

            var expected = Encoding.UTF8.GetBytes(_authOptions.Password);
            var actual = Encoding.UTF8.GetBytes(password ?? string.Empty);
            return actual.Length == expected.Length
                && CryptographicOperations.FixedTimeEquals(actual, expected);
        }
    }
}
