using Microsoft.International.Converters.PinYinConverter;
using Snowflake.Core;

namespace DotNetCore.EventBus.Infrastructure.IdGenerate;

public class IdGenerateExtension
{
    /// <summary>
    /// 生成雪花算法id
    /// </summary>
    /// <returns></returns>
    public static string GenerateSnowflakeId()
    {
        var worker = new IdWorker(1, 1);
        long id = worker.NextId();
        return id.ToString();
    }

    /// <summary>
    /// 生成有序GUID
    /// </summary>
    /// <returns></returns>
    public static string NewSequentialGuid()
    {
        var result = SequentialGuidGeneratorExtension.NewSequentialGuid().ToString("N");
        return result;
    }
}
