using System.Net.Http;
using Flurl.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using System.Text;

namespace DotNetCore.EventBus.Infrastructure.Http;

public class FlurlHttpClient
{
    private readonly ILogger<FlurlHttpClient> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="logger"></param>
    /// <param name="httpClientFactory"></param>
    public FlurlHttpClient(ILogger<FlurlHttpClient> logger, IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// 获取token
    /// </summary>
    /// <param name="request"></param>
    /// <returns></returns>
    public async Task<string> GetToken(string url, string clientId, string clientSecret, TimeSpan? expiry = null)
    {
        // 每次请求从 IHttpClientFactory 取 HttpClient，交由工厂管理连接池/Handler 生命周期
        using var client = new FlurlClient(_httpClientFactory.CreateClient());
        var result = await client.Request(url)
            .WithHeader("content-type", "application/x-www-form-urlencoded")
            .PostUrlEncodedAsync(new
            {
                grant_type = "client_credentials",
                client_id = clientId,
                client_secret = clientSecret,
            })
            .ReceiveJson<JObject>();
        var token = result.GetValue("access_token")?.ToString() ?? throw new InvalidOperationException("access_token参数不能为空");
        return token;
    }

    /// <summary>
    /// Post请求
    /// </summary>
    /// <param name="url"></param>
    /// <param name="request"></param>
    /// <param name="isValidToken"></param>
    /// <param name="token"></param>
    /// <param name="headers"></param>
    /// <param name="timeout">超时时间（单位：秒）</param>
    /// <returns></returns>
    public async Task<FlurlHttpResult> PostJson(string url, string request, bool isValidToken = false, string token = "", Dictionary<string, string> headers = null, int timeout = 10)
    {
        using var client = new FlurlClient(_httpClientFactory.CreateClient());

        var headerList = new Dictionary<string, string>();
        if (isValidToken)
        {
            headerList["Authorization"] = $"Bearer {token}";
        }
        if (headers != null)
        {
            foreach (var header in headers)
            {
                headerList[header.Key] = header.Value;
            }
        }

        // StringContent 自带 Content-Type，避免与请求头重复
        using var content = new StringContent(request, Encoding.UTF8, "application/json");
        var response = await client.Request(url)
            .WithHeaders(headerList)
            .WithTimeout(TimeSpan.FromSeconds(timeout))
            .PostAsync(content);

        // 在释放 client 之前读取响应内容，避免调用方读取已释放的响应流
        return new FlurlHttpResult
        {
            StatusCode = response.StatusCode,
            Content = await response.GetStringAsync(),
        };
    }
}
