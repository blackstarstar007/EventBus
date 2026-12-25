#nullable disable
namespace DotNetCore.EventBus.Dto
{
    public class ApplicationEditRequest
    {
        /// <summary>
        /// 主键ID
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// 应用描述
        /// </summary>
        public string AppDescription { get; set; }

        /// <summary>
        /// 应用ID
        /// </summary>
        public string ClientId { get; set; }

        /// <summary>
        /// 是否重新生成应用密钥
        /// </summary>
        public bool RegenerateSecret { get; set; }

        /// <summary>
        /// 应用状态，0禁用，1启用
        /// </summary>
        public int Status { get; set; } = 1;

        /// <summary>
        /// 备注
        /// </summary>
        public string Remark { get; set; }
    }
}
