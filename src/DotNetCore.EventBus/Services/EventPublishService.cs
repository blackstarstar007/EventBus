using System.Text.Json;
using DotNetCore.EventBus.Infrastructure.Abstractions;
using DotNetCore.EventBus.IServices;
using DotNetCore.EventBus.Infrastructure.Encrypt;
using DotNetCore.EventBus.Infrastructure.Filter;
using DotNetCore.EventBus.Infrastructure.IdGenerate;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Models.Enums;
using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;

namespace DotNetCore.EventBus.Services;

/// <summary>
/// 事件发布服务：查询注册事件，写入发布消息记录并投递队列
/// </summary>
public class EventPublishService : IEventPublishService
{
    private const string ServiceDesc = "【事件总线】";

    private readonly ISqlSugarClient _db;
    private readonly IQueueProducer _queueProducer;
    private readonly EventbusOptions _eventbusOptions;
    private readonly ILogger<EventPublishService> _logger;

    /// <summary>
    /// 构造函数
    /// </summary>
    public EventPublishService(
        ISqlSugarClient db,
        IQueueProducer queueProducer,
        IOptions<EventbusOptions> eventbusOptions,
        ILogger<EventPublishService> logger)
    {
        _db = db;
        _queueProducer = queueProducer;
        _eventbusOptions = eventbusOptions.Value;
        _logger = logger;
    }

    /// <summary>
    /// 按事件编码查询注册事件
    /// </summary>
    public async Task<EventbusRegisterList> GetRegisterByEventCodeAsync(string eventCode)
    {
        return await _db.Queryable<EventbusRegisterList>()
            .Where(x => x.EventCode == eventCode)
            .FirstAsync();
    }

    /// <summary>
    /// 按注册事件ID查询注册事件
    /// </summary>
    public async Task<EventbusRegisterList> GetRegisterByIdAsync(string id)
    {
        return await _db.Queryable<EventbusRegisterList>()
            .Where(x => x.Id == id)
            .FirstAsync();
    }

    /// <summary>
    /// 校验发布消息签名：MD5(事件数据参数按key排序拼接 key=value&amp;... + 应用密钥)
    /// </summary>
    public void ValidatePublishSign(string eventData, string sign, string secret)
    {
        Dictionary<string, object>? parameters;
        try
        {
            parameters = JsonSerializer.Deserialize<Dictionary<string, object>>(eventData);
        }
        catch (JsonException)
        {
            throw new BusOperationException("事件数据不是合法的json对象，无法验证签名");
        }
        if (parameters == null || parameters.Count == 0)
        {
            throw new BusOperationException("事件数据不是合法的json对象，无法验证签名");
        }
        var expectedSign = EncryptExtension.GetSignMd5(parameters, secret);
        if (!string.Equals(expectedSign, sign, StringComparison.OrdinalIgnoreCase))
        {
            throw new BusOperationException("签名验证失败，请检查签名参数");
        }
    }

    /// <summary>
    /// 发布事件消息：校验事件ID唯一性、写入发布记录并投递到队列
    /// </summary>
    public async Task<EventbusPublishMessageRecord> PublishAsync(
        EventbusRegisterList register,
        EventPublishCommand command,
        CancellationToken ct = default)
    {
        if (register == null)
        {
            throw new BusOperationException("注册事件不存在，无法发布消息");
        }

        var eventId = string.IsNullOrWhiteSpace(command.EventId)
            ? IdGenerateExtension.NewSequentialGuid()
            : command.EventId.Trim();
        var isEventIdExists = await _db.Queryable<EventbusPublishMessageRecord>()
            .Where(x => x.EventId == eventId)
            .AnyAsync();
        if (isEventIdExists)
        {
            throw new BusOperationException($"事件ID【{eventId}】已存在，请勿重复发布");
        }

        var record = new EventbusPublishMessageRecord
        {
            Id = IdGenerateExtension.NewSequentialGuid(),
            ClientId = command.ClientId,
            Version = _eventbusOptions.Version,
            EventId = eventId,
            EventCode = register.EventCode,
            EventName = string.IsNullOrWhiteSpace(command.EventName)
                ? register.EventName
                : command.EventName.Trim(),
            GroupCode = register.GroupCode,
            GroupName = register.GroupName,
            BizNo = command.BizNo?.Trim(),
            EventData = command.EventData,
            Status = (int)EventStatusEnums.Unprocessed,
            TryCount = 0,
            Remark = command.Remark,
            CreatedBy = command.CreatedBy,
            CreatedName = command.CreatedName,
            CreatedTime = DateTime.Now,
        };

        var insertResult = await _db.Insertable(record).ExecuteCommandAsync();
        if (insertResult <= 0)
        {
            throw new BusOperationException("发布消息失败，插入数据库失败");
        }

        await _queueProducer.EnqueueAsync(register.GroupCode, register.EventCode, eventId, command.EventData, ct);
        _logger.LogInformation($"{ServiceDesc}，事件消息发布成功，EventId：{eventId}，Version：{record.Version}");
        return record;
    }
}
