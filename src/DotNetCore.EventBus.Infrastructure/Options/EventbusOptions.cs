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
        /// retry count
        /// </summary>
        public int RetryCount { get; set; } = 3;

        /// <summary>
        /// retry interval
        /// </summary>
        public int RetryInterval { get; set; } = 300;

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
