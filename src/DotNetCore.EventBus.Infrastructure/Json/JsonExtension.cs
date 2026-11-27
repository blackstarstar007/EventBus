using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace DotNetCore.EventBus.Infrastructure.Json
{
    public static class JsonExtension
    {
        /// <summary>
        /// 对象转json
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
        public static string ToJson(this object obj)
        {
            if (obj == null) return string.Empty;
            var options = new JsonSerializerOptions();
            options.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;  //JavaScriptEncoder.Create(UnicodeRanges.All);
            var jsonstr = JsonSerializer.Serialize(obj, options: options);
            return jsonstr;
        }

        /// <summary>
        /// json转对象
        /// </summary>
        /// <param name="obj"></param>
        /// <returns></returns>
    public static T ToObj<T>(this string json)
    {
        if (string.IsNullOrEmpty(json)) return default(T);
        var optionsJson = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            // IgnoreNullValues = true,
            PropertyNameCaseInsensitive = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };
        var obj = JsonSerializer.Deserialize<T>(json, optionsJson);
        return obj;
    }

    /// <summary>
    /// 将json字符串格式化为缩进格式，非json内容原样返回
    /// </summary>
    public static string ToFormattedJson(this string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return string.Empty;
        try
        {
            using var document = JsonDocument.Parse(json);
            return JsonSerializer.Serialize(document, new JsonSerializerOptions
            {
                WriteIndented = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            });
        }
        catch (JsonException)
        {
            return json;
        }
    }
}
}