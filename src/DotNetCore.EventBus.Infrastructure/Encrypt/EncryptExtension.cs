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
    /// <param name="value"></param>
    /// <param name="secret"></param>
    /// <returns></returns>
    public static string GetSignMd5(Dictionary<string, object> keyValues, string secret)
    {
        var dic = keyValues.OrderBy(x => x.Key);
        var dicStr = string.Empty;
        foreach (var item in dic)
        {
            if (item.Key.ToLower() == "sign")
            {
                continue;
            }
            dicStr += $"{item.Key.ToLower()}={item.Value}&";
        }
        var data = dicStr + secret;
        Console.WriteLine($"签名字符串：{data}");
        var sign = Md5(data).ToLower();
        return sign;
    }
}
