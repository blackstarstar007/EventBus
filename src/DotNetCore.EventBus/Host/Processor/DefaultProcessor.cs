using System.Net;
using DotNetCore.EventBus.Infrastructure.Cache;
using DotNetCore.EventBus.Infrastructure.Http;
using DotNetCore.EventBus.Infrastructure.IdGenerate;
using DotNetCore.EventBus.Infrastructure.Models.Enums;
using Microsoft.Extensions.Options;
using Flurl.Http;
using Microsoft.Extensions.Logging;
using System.Data;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Models;
using SqlSugar;
using DotNetCore.EventBus.Infrastructure.Enums;
using DotNetCore.EventBus.Infrastructure.Encrypt;
using System.Text.Json;
using System.Text.Encodings.Web;
using System.Diagnostics;
using DotNetCore.EventBus.Host;
using ICacheService = DotNetCore.EventBus.Infrastructure.Cache.ICacheService;

namespace DotNetCore.EventBus.Host.Processor;

/// <summary>
/// 默认处理器类
/// </summary>
public class DefaultProcessor : IProcessor
{
    private readonly ILogger<DefaultProcessor> _logger;
    private readonly EventbusOptions _eventbusOptions;
    private readonly FlurlHttpClient _flurlHttpClient;
    private readonly ISqlSugarClient _db;
    private readonly ICacheService _cacheService;
    private readonly IRetryPolicy _retryPolicy;

    private readonly JsonSerializerOptions _jsonOptions = new JsonSerializerOptions
    {
        // 允许中文、特殊符号等不被转义
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping 
    };


    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="logger"></param>
    /// <param name="eventbusOptions"></param>
    /// <param name="baseItemQuery"></param>
    /// <param name="esClientFactory"></param>
    public DefaultProcessor(ILogger<DefaultProcessor> logger,
        ISqlSugarClient db,
        IOptions<EventbusOptions> eventbusOptions,
        FlurlHttpClient flurlHttpClient,
        ICacheService cacheService,
        IRetryPolicy retryPolicy)
    {
        _logger = logger;
        _db = db;
        _eventbusOptions = eventbusOptions.Value;
        _flurlHttpClient = flurlHttpClient;
        _cacheService = cacheService;
        _retryPolicy = retryPolicy;
    }

    /// <summary>
    /// 处理方法
    /// </summary>
    /// <param name="topic"></param>
    /// <param name="value"></param>
    /// <returns></returns>
    public async Task<bool> ProcessAsync(string eventId, string group, string topic, string value)
    {
        try
        {
            _logger.LogDebug("【事件总线】，事件Id：{@eventId}，事件编码：{@topic}，入参：{@value}", eventId, topic, value);
            if (string.IsNullOrEmpty(value))
            {
                _logger.LogWarning("【事件总线】，事件Id：{@eventId}，事件编码：{@topic}，消息内容为空", eventId, topic);
                return false;
            }
            var eventCode = topic.Replace($"{_eventbusOptions.Prefix}_", "");
            // 获取订阅列表
            var subscribeEventList = await this.GetSubscribeEventList(eventCode);
            var eventSubscribeMessageRecords = await this.GetEventSubscribeMessageRecord(eventId);

            _logger.LogDebug("【事件总线】，事件Id：{@eventId}，事件编码：{@eventCode}，订阅列表总数：{@count}", eventId, eventCode, subscribeEventList.Count);
            foreach (var subscribeEvent in subscribeEventList)
            {
                var isExistRecord = eventSubscribeMessageRecords?
                    .Where(x => x.EventId == eventId && x.SubscribeId == subscribeEvent.Id && x.Status == (int)EventStatusEnums.Successed)
                    .Any();
                if (isExistRecord == true)
                {
                    _logger.LogWarning("【事件总线】，事件Id：{@eventId}，事件编码：{@eventCode}，订阅clientId：{@clientId}，已经执行调用，请勿重复执行", eventId, eventCode, subscribeEvent.ClientId);
                    await WriteGroupLogAsync(group, "INFO", $"订阅应用 {subscribeEvent.ClientId} 已执行事件 {eventCode}（{eventId}），跳过重复执行", eventId);
                    continue;
                }
                var stopwatch = Stopwatch.StartNew();
                var clientId = subscribeEvent.ClientId;
                var tokeUrl = subscribeEvent.TokenUrl;
                var apiUrl = subscribeEvent.ApiUrl;
                var isValidToken = subscribeEvent.IsValidToken ?? false;
                var app = await this.GetApplications(clientId);
                var eventbusSubscribeMessageRecord = new EventbusSubscribeMessageRecord()
                {
                    Id = IdGenerateExtension.NewSequentialGuid(),
                    SubscribeId = subscribeEvent.Id,
                    SubscribeClientId = subscribeEvent.ClientId,
                    EventId = eventId,
                    EventCode = eventCode,
                    EventName = subscribeEvent.EventName,
                    Status = (int)EventStatusEnums.Successed,
                    RequestUrl = apiUrl,
                    RequestContent = value,
                    CreatedTime = DateTime.Now,
                };
                _logger.LogDebug("【事件总线】，事件Id：{@eventId}，事件编码：{@eventCode}，订阅者：{@clientId}，调用执行api：{@apiUrl}", eventId, eventCode, clientId, apiUrl);
                try
                {
                    var token = string.Empty;
                    if (subscribeEvent.AuthType == (int)EventbusAuthType.OAuth2)
                    {
                        token = await this.GetToken(subscribeEvent, app.ClientSecret);
                    }
                    else if (subscribeEvent.AuthType == (int)EventbusAuthType.SignMd5)
                    {
                        var dictObj = JsonSerializer.Deserialize<Dictionary<string, object>>(value, _jsonOptions);
                        var sigin = EncryptExtension.GetSignMd5(dictObj, app.ClientSecret);
                        dictObj["Sign"] = sigin;
                        value = JsonSerializer.Serialize(dictObj, _jsonOptions);
                        // 最新的请求内容
                        eventbusSubscribeMessageRecord.RequestContent = value;
                    }
                    // 订阅方配置的 ApiTimeout 单位为毫秒，转换为秒；未配置时沿用默认 10 秒
                    var timeoutSeconds = subscribeEvent.ApiTimeout is > 0
                        ? Math.Max(1, (int)Math.Ceiling(subscribeEvent.ApiTimeout.Value / 1000d))
                        : 10;
                    var result = await _flurlHttpClient.PostJson(apiUrl, value, isValidToken, token, null, timeoutSeconds);
                    eventbusSubscribeMessageRecord.ResponseStatus = result!.StatusCode;
                    eventbusSubscribeMessageRecord.ResponseContent = result!.Content;
                    if (result.StatusCode >= 200 && result.StatusCode < 300)
                    {
                        _logger.LogDebug("【事件总线】，事件Id：{@eventId}，事件编码：{@eventCode}，订阅者：{@clientId}，执行回调【{@apiUrl}】成功", eventId, eventCode, clientId, apiUrl);
                    }
                    else
                    {
                        eventbusSubscribeMessageRecord.Status = (int)EventStatusEnums.Failed;
                        _logger.LogError("【事件总线】，事件Id：{@eventId}，事件编码：{@eventCode}，订阅者：{@clientId}，执行回调【{@apiUrl}】失败", eventId, eventCode, clientId, apiUrl);
                    }
                }
                catch (FlurlHttpTimeoutException ex)
                {
                    // handle timeout
                    _logger.LogError(ex, "【事件总线】，事件Id：{@eventId}，事件编码：{@eventCode}，订阅者：{@clientId}，执行回调【{@apiUrl}】超时异常", eventId, eventCode, clientId, apiUrl);
                    eventbusSubscribeMessageRecord.ResponseStatus = ex.StatusCode;
                    eventbusSubscribeMessageRecord.Status = (int)EventStatusEnums.Failed;
                    eventbusSubscribeMessageRecord.Remark = "http超时异常，" + ex.StackTrace;
                }
                catch (FlurlHttpException ex)
                {
                    // handle error response
                    _logger.LogError(ex, "【事件总线】，事件Id：{@eventId}，事件编码：{@eventCode}，订阅者：{@clientId}，执行回调【{@apiUrl}】http异常", eventId, eventCode, clientId, apiUrl);
                    eventbusSubscribeMessageRecord.ResponseStatus = ex.StatusCode;
                    eventbusSubscribeMessageRecord.Status = (int)EventStatusEnums.Failed;
                    eventbusSubscribeMessageRecord.Remark = "http异常，" + ex.StackTrace;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "【事件总线】，事件Id：{@eventId}，事件编码：{@eventCode}，订阅者：{@clientId}，执行回调【{@apiUrl}】异常", eventId, eventCode, clientId, apiUrl);
                    eventbusSubscribeMessageRecord.ResponseStatus = 500;
                    eventbusSubscribeMessageRecord.Status = (int)EventStatusEnums.Failed;
                    eventbusSubscribeMessageRecord.Remark = "异常，" + ex.StackTrace;
                }
                finally
                {
                    stopwatch.Stop();
                    eventbusSubscribeMessageRecord.ElapsedMs = stopwatch.ElapsedMilliseconds;
                    await this.CreateEventSubscribeMessageRecord(eventbusSubscribeMessageRecord);
                    _logger.LogInformation("【事件总线】，事件Id：{@eventId}，事件编码：{@eventCode}，订阅者：{@clientId}，执行完成。", eventId, eventCode, subscribeEvent.ClientId);

                    var subscriberSuccess = eventbusSubscribeMessageRecord.Status == (int)EventStatusEnums.Successed;
                    await WriteGroupLogAsync(group, subscriberSuccess ? "INFO" : "ERROR",
                        $"订阅应用 {subscribeEvent.ClientId} 执行事件 {eventCode}（{eventId}），状态：{(subscriberSuccess ? "成功" : "失败")}，响应状态：{eventbusSubscribeMessageRecord.ResponseStatus}",
                        eventId);
                }
            }

            // 修改发布消息状态
            eventSubscribeMessageRecords = await this.GetEventSubscribeMessageRecord(eventId);
            var recordSuccessCount = eventSubscribeMessageRecords.Count(x => x.Status == (int)EventStatusEnums.Successed);
            var isSuccess = subscribeEventList.Count <= recordSuccessCount; // 订阅者执行成功的次数大于等于总的订阅数量
            await this.UpdateEventPublishMessageRecord(eventId, isSuccess);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "【事件总线】，事件Id：{@eventId}，事件名称：{@topic}，处理发生异常", eventId, topic);
            return false;
        }
    }

    /// <summary>
    /// 写入分组消费日志（记录具体订阅应用的消费情况）
    /// </summary>
    private async Task WriteGroupLogAsync(string groupCode, string level, string message, string eventId = null)
    {
        try
        {
            var entity = new EventbusGroupLog
            {
                Id = IdGenerateExtension.NewSequentialGuid(),
                GroupCode = groupCode,
                EventId = eventId,
                Level = level,
                Message = message,
                CreatedTime = DateTime.Now,
            };
            await _db.CopyNew().Insertable(entity).ExecuteCommandAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "【事件总线】，写入分组消费日志失败，分组：{@groupCode}，内容：{@message}", groupCode, message);
        }
    }

    /// <summary>
    /// 获取token
    /// </summary>
    /// <param name="subscribe"></param>
    /// <returns></returns>
    public async Task<string> GetToken(EventbusSubscribeList subscribe, string clientSecret)
    {
        if (subscribe.IsValidToken != true)
        {
            return string.Empty;
        }

        var cacheKey = subscribe.ClientType == (int)ClientTypeEnums.Internal
            ? $"{_eventbusOptions.Prefix}:EventBus:Internal_token"
            : $"{_eventbusOptions.Prefix}:EventBus:{subscribe.ClientId}_token";

        var cached = await _cacheService.GetAsync<string>(cacheKey);
        if (!string.IsNullOrEmpty(cached))
        {
            return cached;
        }

        TimeSpan expiry = TimeSpan.FromHours(1);
        if (subscribe.TokenCacheDuration.HasValue)
        {
            expiry = TimeSpan.FromSeconds((double)subscribe.TokenCacheDuration.Value / 2);
        }

        var token = await _flurlHttpClient.GetToken(subscribe.TokenUrl, subscribe.ClientId, clientSecret, expiry);
        if (!string.IsNullOrEmpty(token))
        {
            await _cacheService.SetAsync(cacheKey, token, expiry);
        }
        return token;
    }

    /// <summary>
    /// 获取应用信息
    /// </summary>
    /// <param name="clientId"></param>
    /// <returns></returns>
    public async Task<Applications> GetApplications(string clientId)
    {
        var result = await _db.CopyNew().Queryable<Applications>().Where(x => x.ClientId == clientId).FirstAsync();
        return result;
    }

    /// <summary>
    /// 通过事件名称获取订阅该事件的列表
    /// </summary>
    /// <param name="eventName"></param>
    /// <returns></returns>
    public async Task<List<EventbusSubscribeList>> GetSubscribeEventList(string eventCode)
    {
        return await _db.CopyNew().Queryable<EventbusSubscribeList>()
            .Where(x => x.EventCode == eventCode)
            .ToListAsync();
    }

    /// <summary>
    /// 获取订阅者执行事件记录
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
    public async Task<List<EventbusSubscribeMessageRecord>> GetEventSubscribeMessageRecord(string eventId)
    {
        var result = await _db.CopyNew().Queryable<EventbusSubscribeMessageRecord>().Where(x => x.EventId == eventId).ToListAsync();
        return result;
    }

    /// <summary>
    /// 新增订阅者执行事件记录
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
    public async Task<bool> CreateEventSubscribeMessageRecord(EventbusSubscribeMessageRecord model)
    {
        var result = await _db.CopyNew().Insertable<EventbusSubscribeMessageRecord>(model).ExecuteCommandAsync();
        return result > 0;
    }

    /// <summary>
    /// 获取消息发布记录原始信息
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
    public async Task<EventbusPublishMessageRecord> GetEventPublishMessageRecord(string eventId)
    {
        var result = await _db.CopyNew().Queryable<EventbusPublishMessageRecord>().Where(x => x.EventId == eventId).FirstAsync();
        return result;
    }

    /// <summary>
    /// 修改订阅者执行记录状态
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
        public async Task<bool> UpdateEventPublishMessageRecord(string eventId, bool isSuccess)
        {
            var status = isSuccess ? EventStatusEnums.Successed : EventStatusEnums.Failed;
            // TryCount 表示已重试次数：只有真正发起重试时才 +1（见 RetryDispatchService），
            // 首次处理不计数，处理成功也不改变。
            var retriesDone = await _db.CopyNew().Queryable<EventbusPublishMessageRecord>()
                .Where(x => x.EventId == eventId)
                .Select(x => x.TryCount)
                .FirstAsync() ?? 0;

            // 失败时根据已重试次数计算下次重试时间；重试次数用尽时保持为空
            DateTime? nextRetryTime = null;
            if (!isSuccess)
            {
                var delay = await _retryPolicy.GetNextRetryDelayAsync(retriesDone);
                if (delay.HasValue)
                {
                    nextRetryTime = DateTime.Now.Add(delay.Value);
                }
            }

            var processedTime = DateTime.Now;
            var updateable = _db.CopyNew().Updateable<EventbusPublishMessageRecord>()
                .SetColumns(x => x.Status == (int)status)
                .SetColumns(x => x.ClaimToken == "")
                .SetColumns(x => x.ClaimExpireTime == null)
                .SetColumns(x => x.ProcessedTime == processedTime);
            if (nextRetryTime.HasValue)
            {
                var scheduleAt = nextRetryTime.Value;
                updateable = updateable.SetColumns(x => x.NextRetryTime == scheduleAt);
            }
            else
            {
                updateable = updateable.SetColumns(x => x.NextRetryTime == null);
            }

            var result = await updateable
                .Where(x => x.EventId == eventId)
                .ExecuteCommandAsync();
            return result > 0;
        }

    /// <summary>
    /// 修改订阅者执行次数
    /// </summary>
    /// <param name="eventId"></param>
    /// <returns></returns>
    public async Task<bool> UpdateEventPublishMessageRecordTryCount(string eventId)
    {
        var result = await _db.CopyNew().Updateable<EventbusPublishMessageRecord>()
            .SetColumns(x => x.TryCount == x.TryCount + 1)
            .Where(x => x.EventId == eventId)
            .ExecuteCommandAsync();
        return result > 0;
    }
}
