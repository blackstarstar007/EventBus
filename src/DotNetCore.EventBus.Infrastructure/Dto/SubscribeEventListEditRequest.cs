namespace DotNetCore.EventBus.Infrastructure.Dto
{
    public class SubscribeEventListEditRequest
    {
        /// <summary>
        /// 主键编号
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// 事件分组编码
        /// </summary>
        public string GroupCode { get; set; }

        /// <summary>
        /// 事件编码
        /// </summary>
        public string EventCode { get; set; }

        /// <summary>
        /// 事件名称
        /// </summary>
        public string EventName { get; set; }

        /// <summary>
        /// 应用类别，0内部应用，1外部应用
        /// </summary>
        public int? ClientType { get; set; } = 1;

        /// <summary>
        /// 订阅应用id
        /// </summary>
        public string ClientId { get; set; }

        /// <summary>
        /// 订阅应用密钥
        /// </summary>
        public string ClientSecret { get; set; }

        /// <summary>
        /// 认证方式，0：OAuth2，1：SignMd5
        /// </summary>
        public int? AuthType { get; set; }

        /// <summary>
        /// 获取token地址
        /// </summary>
        public string TokenUrl { get; set; }

        /// <summary>
        /// 回调api地址
        /// </summary>
        public string ApiUrl { get; set; }

        /// <summary>
        /// token缓存时间，单位秒
        /// </summary>
        public decimal? TokenCacheDuration { get; set; } = 86400M;

        /// <summary>
        /// api请求超时时间，单位秒
        /// </summary>
        public int? ApiTimeout { get; set; } = 3000;

        /// <summary>
        /// 是否验证token
        /// </summary>
        public bool? IsValidToken { get; set; } = true;

        /// <summary>
        /// 备注
        /// </summary>
        public string Remark { get; set; }
    }
}
