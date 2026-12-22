using Confluent.Kafka;
using DotNetCore.EventBus.Infrastructure.Options;

namespace DotNetCore.EventBus.Kafka;

/// <summary>
/// Kafka 客户端安全认证配置构建器
/// </summary>
public static class KafkaClientConfigBuilder
{
    /// <summary>
    /// 校验 Kafka 安全认证配置
    /// </summary>
    public static void Validate(KafkaOptions options)
    {
        if (!IsAuthEnabled(options))
        {
            return;
        }

        var securityProtocol = GetSecurityProtocol(options);
        if (securityProtocol == SecurityProtocol.Plaintext)
        {
            throw new InvalidOperationException("Kafka 启用认证（Kafka:EnableAuth=true）时需要配置 Kafka:SecurityProtocol 为 Ssl / SaslPlaintext / SaslSsl");
        }

        var useSasl = securityProtocol is SecurityProtocol.SaslPlaintext or SecurityProtocol.SaslSsl;
        var useSsl = securityProtocol is SecurityProtocol.Ssl or SecurityProtocol.SaslSsl;

        if (useSasl)
        {
            var saslMechanism = GetSaslMechanism(options);
            if (saslMechanism == SaslMechanism.OAuthBearer)
            {
                throw new InvalidOperationException("Kafka 暂不支持 OAuthBearer 认证，请使用 PLAIN、SCRAM-SHA-256、SCRAM-SHA-512 或 GSSAPI");
            }
            if (saslMechanism is SaslMechanism.Plain or SaslMechanism.ScramSha256 or SaslMechanism.ScramSha512)
            {
                if (string.IsNullOrWhiteSpace(options.SaslUsername) || string.IsNullOrWhiteSpace(options.SaslPassword))
                {
                    throw new InvalidOperationException("Kafka 启用 SASL 认证时需要配置 Kafka:SaslUsername 和 Kafka:SaslPassword");
                }
            }
        }

        if (useSsl)
        {
            _ = ParseEnum(options.SslEndpointIdentificationAlgorithm, SslEndpointIdentificationAlgorithm.Https, "Kafka:SslEndpointIdentificationAlgorithm");
            var hasCertificate = !string.IsNullOrWhiteSpace(options.SslCertificateLocation);
            var hasKey = !string.IsNullOrWhiteSpace(options.SslKeyLocation);
            if (hasCertificate != hasKey)
            {
                throw new InvalidOperationException("Kafka 启用 SSL 双向认证时，Kafka:SslCertificateLocation 与 Kafka:SslKeyLocation 需要同时配置");
            }
        }
    }

    internal static void ApplySecurity(ClientConfig config, KafkaOptions options)
    {
        Validate(options);

        if (!IsAuthEnabled(options))
        {
            config.SecurityProtocol = SecurityProtocol.Plaintext;
            return;
        }

        var securityProtocol = GetSecurityProtocol(options);
        config.SecurityProtocol = securityProtocol;

        var useSasl = securityProtocol is SecurityProtocol.SaslPlaintext or SecurityProtocol.SaslSsl;
        var useSsl = securityProtocol is SecurityProtocol.Ssl or SecurityProtocol.SaslSsl;

        if (useSasl)
        {
            var saslMechanism = GetSaslMechanism(options);
            config.SaslMechanism = saslMechanism;
            if (saslMechanism is SaslMechanism.Plain or SaslMechanism.ScramSha256 or SaslMechanism.ScramSha512)
            {
                if (!string.IsNullOrWhiteSpace(options.SaslUsername))
                {
                    config.SaslUsername = options.SaslUsername;
                }
                if (!string.IsNullOrWhiteSpace(options.SaslPassword))
                {
                    config.SaslPassword = options.SaslPassword;
                }
            }
            else if (saslMechanism == SaslMechanism.Gssapi)
            {
                if (!string.IsNullOrWhiteSpace(options.SaslKerberosServiceName))
                {
                    config.SaslKerberosServiceName = options.SaslKerberosServiceName;
                }
                if (!string.IsNullOrWhiteSpace(options.SaslKerberosPrincipal))
                {
                    config.SaslKerberosPrincipal = options.SaslKerberosPrincipal;
                }
                if (!string.IsNullOrWhiteSpace(options.SaslKerberosKeytab))
                {
                    config.SaslKerberosKeytab = options.SaslKerberosKeytab;
                }
                if (!string.IsNullOrWhiteSpace(options.SaslKerberosKinitCmd))
                {
                    config.SaslKerberosKinitCmd = options.SaslKerberosKinitCmd;
                }
            }
        }

        if (useSsl)
        {
            config.EnableSslCertificateVerification = options.EnableSslCertificateVerification;
            config.SslEndpointIdentificationAlgorithm = ParseEnum(options.SslEndpointIdentificationAlgorithm, SslEndpointIdentificationAlgorithm.Https, "Kafka:SslEndpointIdentificationAlgorithm");
            if (!string.IsNullOrWhiteSpace(options.SslCaLocation))
            {
                config.SslCaLocation = options.SslCaLocation;
            }
            if (!string.IsNullOrWhiteSpace(options.SslCertificateLocation))
            {
                config.SslCertificateLocation = options.SslCertificateLocation;
            }
            if (!string.IsNullOrWhiteSpace(options.SslKeyLocation))
            {
                config.SslKeyLocation = options.SslKeyLocation;
            }
            if (!string.IsNullOrWhiteSpace(options.SslKeyPassword))
            {
                config.SslKeyPassword = options.SslKeyPassword;
            }
        }
    }

    private static bool IsAuthEnabled(KafkaOptions options)
    {
        return options.EnableAuth || GetSecurityProtocol(options) != SecurityProtocol.Plaintext;
    }

    private static SecurityProtocol GetSecurityProtocol(KafkaOptions options)
    {
        return ParseEnum(options.SecurityProtocol, SecurityProtocol.Plaintext, "Kafka:SecurityProtocol");
    }

    private static SaslMechanism GetSaslMechanism(KafkaOptions options)
    {
        return ParseEnum(options.SaslMechanism, SaslMechanism.Plain, "Kafka:SaslMechanism");
    }

    private static TEnum ParseEnum<TEnum>(string? value, TEnum defaultValue, string configName) where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }

        var normalized = Normalize(value);
        foreach (var name in Enum.GetNames<TEnum>())
        {
            if (string.Equals(Normalize(name), normalized, StringComparison.OrdinalIgnoreCase))
            {
                return Enum.Parse<TEnum>(name);
            }
        }

        throw new InvalidOperationException($"{configName} 配置无效：{value}，可选值：{string.Join("/", Enum.GetNames<TEnum>())}");
    }

    private static string Normalize(string value)
    {
        return value.Replace("_", string.Empty)
            .Replace("-", string.Empty)
            .Replace(" ", string.Empty)
            .Trim();
    }
}
