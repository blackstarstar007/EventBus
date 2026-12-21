namespace DotNetCore.EventBus.Infrastructure.Options
{
    /// <summary>
    /// Kafka 队列配置
    /// </summary>
    public class KafkaOptions
    {
        /// <summary>
        /// Kafka 服务地址，多个地址用英文逗号分隔
        /// </summary>
        public string BootstrapServers { get; set; } = string.Empty;

        /// <summary>
        /// 是否启用 Kafka 安全认证（SASL / SSL），默认 false；未启用时无需配置认证相关项
        /// </summary>
        public bool EnableAuth { get; set; } = false;

        /// <summary>
        /// 安全协议：Plaintext / Ssl / SaslPlaintext / SaslSsl，默认 Plaintext
        /// </summary>
        public string SecurityProtocol { get; set; } = "Plaintext";

        /// <summary>
        /// SASL 认证机制：Plain / ScramSha256 / ScramSha512 / Gssapi，默认 Plain
        /// </summary>
        public string SaslMechanism { get; set; } = "Plain";

        /// <summary>
        /// SASL 用户名（PLAIN / SCRAM 认证必填）
        /// </summary>
        public string SaslUsername { get; set; } = string.Empty;

        /// <summary>
        /// SASL 密码（PLAIN / SCRAM 认证必填）
        /// </summary>
        public string SaslPassword { get; set; } = string.Empty;

        /// <summary>
        /// Kerberos 服务名（GSSAPI 认证时可选，默认 kafka）
        /// </summary>
        public string SaslKerberosServiceName { get; set; } = string.Empty;

        /// <summary>
        /// Kerberos 主体（GSSAPI 认证时可选）
        /// </summary>
        public string SaslKerberosPrincipal { get; set; } = string.Empty;

        /// <summary>
        /// Kerberos keytab 文件路径（GSSAPI 认证时可选）
        /// </summary>
        public string SaslKerberosKeytab { get; set; } = string.Empty;

        /// <summary>
        /// Kerberos kinit 命令路径（GSSAPI 认证时可选）
        /// </summary>
        public string SaslKerberosKinitCmd { get; set; } = string.Empty;

        /// <summary>
        /// CA 证书文件路径（SSL / SASL_SSL 时可选）
        /// </summary>
        public string SslCaLocation { get; set; } = string.Empty;

        /// <summary>
        /// 客户端证书文件路径（SSL 双向认证时与 SslKeyLocation 同时配置）
        /// </summary>
        public string SslCertificateLocation { get; set; } = string.Empty;

        /// <summary>
        /// 客户端私钥文件路径（SSL 双向认证时与 SslCertificateLocation 同时配置）
        /// </summary>
        public string SslKeyLocation { get; set; } = string.Empty;

        /// <summary>
        /// 客户端私钥密码（可选）
        /// </summary>
        public string SslKeyPassword { get; set; } = string.Empty;

        /// <summary>
        /// 是否校验服务端证书，默认 true；自签名证书可设为 false 或配置 SslCaLocation
        /// </summary>
        public bool EnableSslCertificateVerification { get; set; } = true;

        /// <summary>
        /// SSL 主机名校验算法：Https / None，默认 Https
        /// </summary>
        public string SslEndpointIdentificationAlgorithm { get; set; } = "Https";

        /// <summary>
        /// 消费者组前缀；实际 GroupId 会拼接事件总线分组编码
        /// </summary>
        public string GroupId { get; set; } = "eventbus";

        /// <summary>
        /// Topic 前缀；为空时使用 EventBus:Prefix
        /// </summary>
        public string TopicPrefix { get; set; } = string.Empty;

        /// <summary>
        /// 是否自动创建 Topic
        /// </summary>
        public bool AutoCreateTopics { get; set; } = true;

        /// <summary>
        /// 自动创建 Topic 时的分区数
        /// </summary>
        public int NumPartitions { get; set; } = 1;

        /// <summary>
        /// 自动创建 Topic 时的副本数
        /// </summary>
        public short ReplicationFactor { get; set; } = 1;

        /// <summary>
        /// 单次拉取的最大消息数
        /// </summary>
        public int BatchSize { get; set; } = 50;

        /// <summary>
        /// 单次拉取消息的等待超时时间（毫秒）
        /// </summary>
        public int ConsumeTimeoutMs { get; set; } = 100;
    }
}
