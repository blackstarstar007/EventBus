using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DotNetCore.EventBus.Infrastructure.Options
{
    public class EventbusOptions
    {
        /// <summary>
        /// Provider type: "Default", "Redis", "Kafka"
        /// </summary>
        public string Provider { get; set; } = "Default";

        /// <summary>
        /// 前缀标识
        /// </summary>
        public string Prefix { get; set; }

        /// <summary>
        /// 队列消息体版本号，写入 QueueMessage.Version；消费端接受 1 到该版本号的消息
        /// </summary>
        public int MessageVersion { get; set; } = 1;

        /// <summary>
        /// 重试间隔（分钟，英文逗号分隔）。数组长度即重试次数，
        /// 如 "5,10,30" 表示最多重试 3 次：第 1 次 5 分钟后、第 2 次 10 分钟后、第 3 次 30 分钟后。
        /// 数据库 eventbus_config 中存在配置时优先使用数据库配置，否则使用此项。
        /// </summary>
        public string RetryIntervals { get; set; } = "5,10,30";

        /// <summary>
        /// 是否开启发布消息签名校验
        /// </summary>
        public bool ValidateSign { get; set; } = false;

        /// <summary>
        /// 消息认领超时时间（秒），超时后其他实例可重新认领
        /// </summary>
        public int ClaimTimeoutSeconds { get; set; } = 120;
    }
}
