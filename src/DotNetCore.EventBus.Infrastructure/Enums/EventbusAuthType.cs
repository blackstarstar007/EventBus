namespace DotNetCore.EventBus.Infrastructure.Enums;

public enum EventbusAuthType
{
    /// <summary>
    /// oauth2.0认证
    /// </summary>
    OAuth2 = 0,
    /// <summary>
    /// 签名
    /// </summary>
    SignMd5 = 1,
}
