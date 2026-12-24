using DotNetCore.EventBus.Infrastructure.Filter;
using DotNetCore.EventBus.Infrastructure.IdGenerate;
using DotNetCore.EventBus.Infrastructure.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using DotNetCore.EventBus.Infrastructure.Results;
using DotNetCore.EventBus.Infrastructure.Paged;
using ICacheService = DotNetCore.EventBus.Infrastructure.Cache.ICacheService;
using DotNetCore.EventBus.Infrastructure.Dto;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Options;
using DotNetCore.EventBus.Infrastructure.Encrypt;
using DotNetCore.EventBus.Infrastructure.Abstractions;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Samples.DotNetCore.EventBus.Controllers
{
    /// <summary>
    /// 事件服务
    /// </summary>
    [AllowAnonymous]
    [Route("[controller]")]
    public class EventBusController : Controller
    {
        private readonly ILogger<EventBusController> _logger;
        private readonly ISqlSugarClient _db;
        private readonly ICacheService _cacheService;
        private readonly EventbusOptions _eventbusOptions;
        private readonly IQueueProducer _queueProducer;



        public EventBusController(ILogger<EventBusController> logger,
            ISqlSugarClient db, 
            ICacheService cacheService,
            IOptions<EventbusOptions> eventbusOptions,
            IQueueProducer queueProducer)
        {
            _logger = logger;
            _db = db; 
            _cacheService = cacheService;
            _eventbusOptions = eventbusOptions.Value;
            _queueProducer = queueProducer;
        }

        /*
        [HttpGet("Index")]
        public IActionResult Index()
        {
            return View();
        }
        */

        /// <summary>
        /// 注册事件
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("RegisterEventAsync")]
        public async Task<ResultMessage<bool>> RegisterEventAsync([FromBody] EventBusRegisterRequest request)
        {
            var result = new ResultMessage<bool>();
            _logger.LogInformation("【事件总线】，注册事件，{@request}", request);
            if (string.IsNullOrEmpty(request.EventName))
            {
                throw new BusOperationException("事件名称不能为空");
            }
            var isExists = await _db.Queryable<EventbusRegisterList>()
                .Where(x => x.EventName == request.EventName)
                .AnyAsync();
            if (isExists)
            {
                throw new BusOperationException("请勿重复注册名称相同的事件");
            }
            // 订阅事件
            var model = new EventbusRegisterList()
            {
                Id = IdGenerateExtension.NewSequentialGuid(),
                EventName = request.EventName,
                EventParams = request.EventParams,
                CreatedTime = DateTime.Now,
            };
            var res = await _db.Insertable<EventbusRegisterList>(model).ExecuteCommandAsync();
            if (res <= 0)
            {
                throw new BusOperationException("注册事件失败");
            }
            // var topicName = $"{_kafkaOptions.Value.TopicPrefix}_{request.EventName}";
            // var kafkaRes = await _kafkaConsumerClient.CreateTopics(new List<string>() { topicName });
            // if (!kafkaRes)
            // {
            //     throw new BusOperationException("注册事件topic失败");
            // }
            return result.SetSuccess(true);
        }

        /// <summary>
        /// 删除注册事件
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        /*
        [HttpPost("DeleteEventAsync")]
        public async Task<ResultMessage<bool>> DeleteEventAsync([FromBody] DeleteEventBusRegisterRequest request)
        {
            var result = new ResultMessage<bool>();
            _logger.LogInformation("【事件总线】，删除注册事件，{@request}", request);
            if (string.IsNullOrWhiteSpace(request.Id))
            {
                throw new BusOperationException("事件Id不能为空");
            }
            var isExists = await _db.Queryable<EventbusRegisterList>()
                .Where(x => x.Id == request.Id)
                .AnyAsync();
            if (!isExists)
            {
                throw new BusOperationException("注册事件不存在");
            }
            var res = await _db.Deleteable<EventbusRegisterList>().Where(x => x.Id == request.Id).ExecuteCommandAsync();
            if (res <= 0)
            {
                throw new BusOperationException("删除注册事件失败");
            }
            // var topicName = $"{_kafkaOptions.Value.TopicPrefix}_{request.EventName}";
            // await _kafkaConsumerClient.DeleteTopics(new List<string>() { topicName });
            return result.SetSuccess(true);
        }
        */

        /// <summary>
        /// 获取注册事件列表
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpGet("GetRegisterEventListAsync")]
        public async Task<ResultMessage<Page<QueryEventbusRegisterListResponse>>> GetRegisterEventListAsync([FromQuery] GetEventbusRegisterListRequest request)
        {
            var result = new ResultMessage<Page<QueryEventbusRegisterListResponse>>();
            _logger.LogInformation("【事件总线】，获取注册事件列表，{@request}", request);
            RefAsync<int> total = 0;
            var data = await _db.Queryable<EventbusRegisterList>()
                .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
                .Select(x => new QueryEventbusRegisterListResponse()
                {
                    Id = x.Id,
                    EventName = x.EventName,
                    EventParams = x.EventParams,
                    CreatedTime = x.CreatedTime,
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            // var list = new Page<QueryEventbusRegisterListResponse>(request.PageIndex, request.PageSize, data, total);
            // result.SetSuccess(list);
            var totalPage = (total + request.PageSize - 1) / request.PageSize;
            var page = new Page<QueryEventbusRegisterListResponse>(request.PageIndex, request.PageSize, data, total);
            result.SetSuccess(page);
            return result;
        }

        /// <summary>
        /// 订阅事件消息
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("SubscribeAsync")]
        public async Task<ResultMessage<bool>> SubscribeAsync([FromBody] EventBusSubscribeRequest request)
        {
            var result = new ResultMessage<bool>();
            _logger.LogInformation("【事件总线】，订阅事件，{@request}", request);
            if (string.IsNullOrEmpty(request.EventName))
            {
                throw new BusOperationException("事件名称不能为空");
            }
            if (string.IsNullOrEmpty(request.ClientId))
            {
                throw new BusOperationException("订阅者clienetId不能为空");
            }
            var application = await _db.Queryable<Applications>()
                .Where(x => x.ClientId == request.ClientId)
                .FirstAsync();
            if (application == null)
            {
                throw new BusOperationException("订阅应用不存在");
            }
            var isExists = await _db.Queryable<EventbusSubscribeList>()
                .Where(x => x.ClientId == request.ClientId && x.EventName == request.EventName)
                .WhereIF(!string.IsNullOrEmpty(request.Id), x => x.Id != request.Id)
                .AnyAsync();
            if (isExists)
            {
                throw new BusOperationException("请勿重复订阅");
            }
            if (string.IsNullOrEmpty(request.Id))
            {
                // 新增，订阅事件信息
                var model = new EventbusSubscribeList()
                {
                    Id = IdGenerateExtension.NewSequentialGuid(),
                    EventName = request.EventName,
                    ClientType = request.ClientType,
                    ClientId = request.ClientId,
                    ApiUrl = request.ApiUrl.Trim(),
                    TokenUrl = request.TokenUrl.Trim(),
                    IsValidToken = request.IsValidToken,
                    TokenCacheDuration = request.TokenCacheDuration,
                    Remark = request.Remark,
                    CreatedBy = request.Operator,
                    CreatedName = request.Operator,
                    CreatedTime = DateTime.Now,
                };
                var res = await _db.Insertable<EventbusSubscribeList>(model).ExecuteCommandAsync();
                if (res <= 0)
                {
                    throw new BusOperationException("新增订阅失败");
                }
            }
            else
            {
                var res = await _db.Updateable<EventbusSubscribeList>()
                     .SetColumns(x => x.EventName == request.EventName)
                     .SetColumns(x => x.ClientId == request.ClientId)
                     .SetColumns(x => x.ClientType == request.ClientType)
                     .SetColumns(x => x.ApiUrl == request.ApiUrl.Trim())
                     .SetColumns(x => x.TokenUrl == request.TokenUrl.Trim())
                     .SetColumns(x => x.IsValidToken == request.IsValidToken)
                     .SetColumns(x => x.TokenCacheDuration == request.TokenCacheDuration)
                     .SetColumns(x => x.Remark == request.Remark)
                     .SetColumns(x => x.ModifiedBy == request.Operator)
                     .SetColumns(x => x.ModifiedName == request.Operator)
                     .SetColumns(x => x.ModifiedTime == DateTime.Now)
                     .Where(x => x.Id == request.Id)
                     .ExecuteCommandAsync();
                if (res <= 0)
                {
                    throw new BusOperationException("修改订阅失败");
                }
            }
            var cacheKey = $"{_eventbusOptions.Prefix}:EventBus:SubscribeEventList_{request.EventName}";
            await _cacheService.RemoveAsync(cacheKey);
            return result.SetSuccess(true);
        }

        /// <summary>
        /// 取消订阅消息
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("CancelSubscribeAsync")]
        public async Task<ResultMessage<bool>> CancelSubscribeAsync([FromBody] EventBusSubscribeRequest request)
        {
            var result = new ResultMessage<bool>();
            _logger.LogInformation("【事件总线】，取消订阅事件，{@request}", request);
            var res = await _db.Deleteable<EventbusSubscribeList>()
                .Where(x => x.Id == request.Id)
                .ExecuteCommandAsync();
            if (res <= 0)
            {
                throw new BusOperationException("取消订阅失败");
            }
            return result.SetSuccess(true);
        }

        /// <summary>
        /// 获取订阅事件列表
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpGet("GetSubscribeListAsync")]
        public async Task<ResultMessage<Page<QueryEventbusSubscribeListResponse>>> GetSubscribeListAsync([FromQuery] GetSubscribeListRequest request)
        {
            var result = new ResultMessage<Page<QueryEventbusSubscribeListResponse>>();
            _logger.LogInformation("【事件总线】，获取订阅事件列表，{@request}", request);
            RefAsync<int> total = new();
            // var result = new PagedResult<List<QueryEventbusSubscribeListResponse>>();
            var data = await _db.Queryable<EventbusSubscribeList>()
                .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
                 .WhereIF(!string.IsNullOrEmpty(request.ClientId), x => x.ClientId == request.ClientId)
                .Select(x => new QueryEventbusSubscribeListResponse()
                {
                    Id = x.Id,
                    EventName = x.EventName,
                ClientId = x.ClientId,
                ClientType = x.ClientType,
                TokenUrl = x.TokenUrl,
                    ApiUrl = x.ApiUrl,
                    IsValidToken = x.IsValidToken,
                    TokenCacheDuration = x.TokenCacheDuration,
                    Remark = x.Remark,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                    ModifiedBy = x.ModifiedBy,
                    ModifiedName = x.ModifiedName,
                    ModifiedTime = x.ModifiedTime,
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            var totalPage = (total + request.PageSize - 1) / request.PageSize;
            // var result = new PagedResult<List<QueryEventbusSubscribeListResponse>>(new PagedInfo(request.PageIndex, request.PageSize, totalPage, total), data);
            var page = new Page<QueryEventbusSubscribeListResponse>(request.PageIndex, request.PageSize, data, total);
            result.SetSuccess(page);
            return result;
        }

        /// <summary>
        /// 发布事件消息
        /// </summary>
        /// <param name="request"></param>
        /// <returns></returns>
        [HttpPost("PublishAsync")]
        public async Task<ResultMessage<bool>> PublishAsync([FromBody] EventBusPublishRequest request)
        {
            var result = new ResultMessage<bool>();
            _logger.LogInformation("【事件总线】，发送事件消息，{@request}", request);
            if (string.IsNullOrEmpty(request.ClientId))
            {
                throw new BusOperationException("应用id不能为空");
            }
            if (string.IsNullOrEmpty(request.EventCode))
            {
                throw new BusOperationException("发布消息代码不能为空");
            }
            if (string.IsNullOrEmpty(request.EventData))
            {
                throw new BusOperationException("发布消息内容不能为空");
            }
            var register = await _db.Queryable<EventbusRegisterList>()
               .Where(x => x.EventCode == request.EventCode)
               .FirstAsync();
            if (register == null)
            {
                throw new BusOperationException("未注册的事件代码，发布消息失败");
            }
            var needValidateSign = _eventbusOptions.ValidateSign || !string.IsNullOrWhiteSpace(request.Sign);
            if (needValidateSign)
            {
                var application = await _db.Queryable<Applications>()
                    .Where(x => x.ClientId == request.ClientId)
                    .FirstAsync();
                if (application == null || application.Status != 1)
                {
                    throw new BusOperationException("发布应用不存在或已禁用，无法验证签名");
                }
                if (string.IsNullOrWhiteSpace(request.Sign))
                {
                    throw new BusOperationException("签名参数不能为空");
                }
                ValidatePublishSign(request.EventData, request.Sign, application.ClientSecret);
            }
            var eventId = string.IsNullOrWhiteSpace(request.EventId)
                ? IdGenerateExtension.NewSequentialGuid()
                : request.EventId.Trim();
            var isEventIdExists = await _db.Queryable<EventbusPublishMessageRecord>()
                .Where(x => x.EventId == eventId)
                .AnyAsync();
            if (isEventIdExists)
            {
                throw new BusOperationException($"事件ID【{eventId}】已存在，请勿重复发布");
            }
            var record = new EventbusPublishMessageRecord()
            {
                Id = IdGenerateExtension.NewSequentialGuid(),
                ClientId = request.ClientId,
                Version = _eventbusOptions.Version,
                EventId = eventId,
                EventCode = request.EventCode,
                EventName = string.IsNullOrWhiteSpace(request.EventName)
                    ? register.EventName
                    : request.EventName.Trim(),
                GroupCode = register.GroupCode,
                GroupName = register.GroupName,
                BizNo = request.BizNo?.Trim(),
                EventData = request.EventData,
                Status = (int)EventStatusEnums.Unprocessed,
                CreatedTime = DateTime.Now,
            };
            var epmrRes = await _db.Insertable<EventbusPublishMessageRecord>(record).ExecuteCommandAsync();
            if (epmrRes <= 0)
            {
                throw new BusOperationException("发布消息失败，插入数据库失败");
            }
            await _queueProducer.EnqueueAsync(register.GroupCode, register.EventCode, eventId, request.EventData, HttpContext.RequestAborted);
            // var topicName = $"{_kafkaOptions.Value.TopicPrefix}_{request.EventName}";
            // var kafkaResult = await _kafkaProduceClient.Produce(topicName, request);
            // if (!kafkaResult)
            // {
            //     throw new BusOperationException("发布消息失败");
            // }
            return result.SetSuccess(true);
        }

        /// <summary>
        /// 获取消息列表
        /// </summary>
        /// <returns></returns>
        [HttpGet("GetEventPublishMessageRecordAsync")]
        public async Task<ResultMessage<Page<EventbusPublishMessageRecordResponse>>> GetEventPublishMessageRecordAsync([FromQuery] GetEventbusPublishMessageRecordRequest request)
        {
            var result = new ResultMessage<Page<EventbusPublishMessageRecordResponse>>();
            _logger.LogInformation("【事件总线】，获取消息列表，{@request}", request);
            RefAsync<int> total = new();
            // var result = new ResultMessage<Page<EventbusPublishMessageRecordResponse>>();
            var data = await _db.Queryable<EventbusPublishMessageRecord>()
                .WhereIF(!string.IsNullOrEmpty(request.EventId), x => x.EventId == request.EventId)
                .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
                .WhereIF(!string.IsNullOrEmpty(request.ClientId), x => x.ClientId == request.ClientId)
                .WhereIF(!string.IsNullOrEmpty(request.BizNo), x => x.BizNo == request.BizNo)
                .WhereIF(request.Status.HasValue, x => x.Status == request.Status)
                .Select(x => new EventbusPublishMessageRecordResponse()
                {
                    Id = x.Id,
                    EventName = x.EventName,
                    GroupCode = x.GroupCode,
                    GroupName = x.GroupName,
                    ClientId = x.ClientId,
                    BizNo = x.BizNo,
                    // EventData = x.EventData,
                    EventId = x.EventId,
                    Status = x.Status,
                    TryCount = x.TryCount,
                    ClaimToken = x.ClaimToken,
                    ClaimExpireTime = x.ClaimExpireTime,
                    // Remark = x.Remark,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                    ProcessedTime = x.ProcessedTime,
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            var totalPage = (total + request.PageSize - 1) / request.PageSize;
            // var result = new PagedResult<List<EventbusPublishMessageRecordResponse>>(new PagedInfo(request.PageIndex, request.PageSize, totalPage, total), data);
            var page = new Page<EventbusPublishMessageRecordResponse>(request.PageIndex, request.PageSize, data, total);
            result.SetSuccess(page);
            return result;
        }

        /// <summary>
        /// 获取消息详情
        /// </summary>
        /// <returns></returns>
        /*
        [HttpGet("GetEventPublishMessageRecordDetailAsync")]
        public async Task<ResultMessage<EventbusPublishMessageRecordResponse>> GetEventPublishMessageRecordDetailAsync([FromQuery] string id)
        {
            var result = new ResultMessage<EventbusPublishMessageRecordResponse>();
            var data = await _db.Queryable<EventbusPublishMessageRecord>()
                .Where(x => x.Id == id)
                .Select(x => new EventbusPublishMessageRecordResponse()
                {
                    Id = x.Id,
                    EventName = x.EventName,
                    GroupCode = x.GroupCode,
                    GroupName = x.GroupName,
                    ClientId = x.ClientId,
                    BizNo = x.BizNo,
                    EventData = x.EventData,
                    EventId = x.EventId,
                    Status = x.Status,
                    TryCount = x.TryCount,
                    ClaimToken = x.ClaimToken,
                    ClaimExpireTime = x.ClaimExpireTime,
                    Remark = x.Remark,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                    ProcessedTime = x.ProcessedTime,
                }).FirstAsync();

            return result.SetSuccess(data);
        }
        */

        /// <summary>
        /// 获取订阅者执行记录列表
        /// </summary>
        /// <returns></returns>
        [HttpGet("GetEventSubscribeMessageRecordAsync")]
        public async Task<ResultMessage<Page<EventbusSubscribeMessageRecordResponse>>> GetEventSubscribeMessageRecordAsync([FromQuery] GetEventbusSubscribeMessageRecordRequest request)
        {
            var result = new ResultMessage<Page<EventbusSubscribeMessageRecordResponse>>();
            _logger.LogInformation("【事件总线】，获取订阅者执行记录列表，{@request}", request);
            RefAsync<int> total = new();
            // var result = new PagedResult<List<EventbusSubscribeMessageRecordResponse>>();
            var data = await _db.Queryable<EventbusSubscribeMessageRecord>()
                .WhereIF(!string.IsNullOrEmpty(request.EventId), x => x.EventId == request.EventId)
                .WhereIF(!string.IsNullOrEmpty(request.EventName), x => x.EventName == request.EventName)
                .WhereIF(!string.IsNullOrEmpty(request.SubscribeClientId), x => x.SubscribeClientId == request.SubscribeClientId)
                .WhereIF(request.Status.HasValue, x => x.Status == request.Status)
                .Select(x => new EventbusSubscribeMessageRecordResponse()
                {
                    Id = x.Id,
                    SubscribeId = x.SubscribeId,
                    SubscribeClientId = x.SubscribeClientId,
                    EventId = x.EventId,
                    EventName = x.EventName,
                    Status = x.Status,
                    // Remark = x.Remark,
                    RequestUrl = x.RequestUrl,
                    // RequestContent = x.RequestContent,
                    // ResponseContent = x.ResponseContent,
                    ResponseStatus = x.ResponseStatus,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                })
                .OrderByDescending(x => x.CreatedTime)
                .ToPageListAsync(request.PageIndex, request.PageSize, total);
            var totalPage = (total + request.PageSize - 1) / request.PageSize;
            //var result = new PagedResult<List<EventbusSubscribeMessageRecordResponse>>(new PagedInfo(request.PageIndex, request.PageSize, totalPage, total), data);
            var page = new Page<EventbusSubscribeMessageRecordResponse>(request.PageIndex, request.PageSize, data, total);
            result.SetSuccess(page);
            return result;
        }

        /// <summary>
        /// 获取订阅者执行记录详情
        /// </summary>
        /// <returns></returns>
        /*
        [HttpGet("GetEventSubscribeMessageRecordDetailAsync")]
        public async Task<ResultMessage<EventbusSubscribeMessageRecordResponse>> GetEventSubscribeMessageRecordDetailAsync([FromQuery] string id)
        {
            var result = new ResultMessage<EventbusSubscribeMessageRecordResponse>();
            _logger.LogInformation("【事件总线】，获取订阅者执行记录详情，{@id}", id);
            // var result = new Result<EventbusSubscribeMessageRecordResponse>();
            var data = await _db.Queryable<EventbusSubscribeMessageRecord>()
                .Where(x => x.Id == id)
                .Select(x => new EventbusSubscribeMessageRecordResponse()
                {
                    Id = x.Id,
                    SubscribeId = x.SubscribeId,
                    SubscribeClientId = x.SubscribeClientId,
                    EventId = x.EventId,
                    EventName = x.EventName,
                    Status = x.Status,
                    Remark = x.Remark,
                    RequestUrl = x.RequestUrl,
                    RequestContent = x.RequestContent,
                    ResponseContent = x.ResponseContent,
                    ResponseStatus = x.ResponseStatus,
                    CreatedBy = x.CreatedBy,
                    CreatedName = x.CreatedName,
                    CreatedTime = x.CreatedTime,
                }).FirstAsync();

            return result.SetSuccess(data);
        }
        */

        /// <summary>
        /// 校验发布消息签名：MD5(事件数据参数按key排序拼接 key=value&amp;... + 应用密钥)
        /// </summary>
        private static void ValidatePublishSign(string eventData, string sign, string secret)
        {
            Dictionary<string, object> parameters;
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
    }
}
