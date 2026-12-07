using System.Security.Cryptography;
using System.Text;

namespace DotNetCore.EventBus.Infrastructure.Encrypt;

public class EncryptExtension
{
    public static string Md5(string str)
    {
        Encoding encode = Encoding.UTF8;
        var cl = str;
        var md5 = MD5.Create();
        var s = md5.ComputeHash(encode.GetBytes(cl));
        return s.Aggregate("", (current, t) => current + t.ToString("x2"));
    }
    
    /// <summary>
    /// 获取md5加密签名
    /// </summary>
    /// <param name="keyValues"></param>
    /// <param name="secret"></param>
    /// <returns></returns>
    public static string GetSignMd5(Dictionary<string, object> keyValues, string secret)
    {
        if (keyValues == null || keyValues.Count == 0)
        {
            return Md5(secret ?? string.Empty).ToLowerInvariant();
        }

        var builder = new StringBuilder();
        foreach (var item in keyValues.OrderBy(x => x.Key))
        {
            if (item.Key.ToLower() == "sign")
            {
                continue;
            }
            builder.Append(item.Key.ToLower())
                .Append('=')
                .Append(item.Value)
                .Append('&');
        }
        builder.Append(secret);
        return Md5(builder.ToString()).ToLowerInvariant();
    }
}
