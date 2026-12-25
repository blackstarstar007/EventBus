#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Dto;
public class EventbusPublishMessageRecordResponse
{
    /// <summary>
    /// Desc:主键编号
    /// Default:
    /// Nullable:False
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    /// Desc: 发布事件消息应用id
    /// Default:
    /// Nullable:False
    /// </summary>
    public string ClientId { get; set; }

    /// <summary>
    /// Desc: 业务标识（订单号、交易号等唯一特性字段）
    /// </summary>
    public string BizNo { get; set; }

    /// <summary>
    /// Desc: 事件id
    /// Default:
    /// Nullable:False
    /// </summary>
    public string EventId { get; set; }

    /// <summary>
    /// Desc:事件编码
    /// </summary>
    public string EventCode { get; set; }

    /// <summary>
    /// 执行队列编码
    /// </summary>
    public string GroupCode { get; set; }

    /// <summary>
    /// 执行队列名称
    /// </summary>
    public string GroupName { get; set; }

    /// <summary>
    /// Desc:事件名称
    /// Default:
    /// Nullable:False
    /// </summary>
    public string EventName { get; set; }


    /// <summary>
    /// Desc: 事件消息业务json数据
    /// Default:
    /// Nullable:False
    /// </summary>   
    public string EventData { get; set; }

    /// <summary>
    /// Desc: 消息状态 0未处理，1处理成功，2处理失败
    /// Default:
    /// Nullable:False
    /// </summary>
    public int? Status { get; set; }

    /// <summary>
    /// 已重试次数（首次处理及处理成功均为 0）
    /// </summary>
    public int? TryCount { get; set; } = 0;

    /// <summary>
    /// 消息认领令牌
    /// </summary>
    public string ClaimToken { get; set; }

    /// <summary>
    /// 认领过期时间
    /// </summary>
    public DateTime? ClaimExpireTime { get; set; }

    /// <summary>
    /// 对应的订阅消息执行记录数
    /// </summary>
    public int SubscribeRecordCount { get; set; }

    /// <summary>
    /// Desc: 备注
    /// Default:
    /// Nullable:False
    /// </summary>
    public string Remark { get; set; }

    /// <summary>
    /// Desc:创建人id
    /// Default:
    /// Nullable:True
    /// </summary>    
    public string CreatedBy { get; set; }

    /// <summary>
    /// Desc:创建人名称
    /// Default:
    /// Nullable:True
    /// </summary>
    public string CreatedName { get; set; }

    /// <summary>
    /// Desc:创建时间
    /// Default:
    /// Nullable:True
    /// </summary>
    public DateTime? CreatedTime { get; set; }

    /// <summary>
    /// 执行完成时间
    /// </summary>
    public DateTime? ProcessedTime { get; set; }
}