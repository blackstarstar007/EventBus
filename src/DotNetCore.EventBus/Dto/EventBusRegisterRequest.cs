#nullable disable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Dto;
public class EventBusRegisterRequest
{
    /// <summary>
    /// 事件名称
    /// </summary>
    public string EventName { get; set; }

    /// <summary>
    /// 事件参数
    /// </summary>
    public string EventParams { get; set; }
}


public class DeleteEventBusRegisterRequest
{
    /// <summary>
    /// 事件名称
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    /// 事件名称
    /// </summary>
    public string EventName { get; set; }
}
