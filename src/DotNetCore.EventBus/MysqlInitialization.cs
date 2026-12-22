using DotNetCore.EventBus.Infrastructure.IdGenerate;
using DotNetCore.EventBus.Infrastructure.Models;
using DotNetCore.EventBus.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;

namespace DotNetCore.EventBus
{
    /// <summary>
    /// mysql init 
    /// </summary>
    public class MysqlInitialization
    {
        private readonly ILogger<MysqlInitialization> _logger;
        private readonly IOptions<EventbusOptions> _eventbusOptions;
        // private readonly KafkaConsumerClient _kafkaConsumerClient;
        private readonly ISqlSugarClient _db;

        /// <summary>
        /// mysql init
        /// </summary>
        /// <param name="logger"></param>
        /// <param name="eventbusOptions"></param>
        /// <param name="kafkaConsumerClient"></param>
        /// <param name="db"></param>
        public MysqlInitialization(ILogger<MysqlInitialization> logger,
            IOptions<EventbusOptions> eventbusOptions,
            ISqlSugarClient db)
        {
            _logger = logger;
            _eventbusOptions = eventbusOptions;
            _db = db;
        }

        public async Task InitializeAsync()
        {
            // Dapper.DefaultTypeMap.MatchNamesWithUnderscores = true;

            // 数据库不存在时先创建（连接串里配置的 Database）
            EnsureDatabase();

            _db.CodeFirst.InitTables(
                typeof(Applications),
                typeof(EventbusGroup),
                typeof(EventbusRegisterList),
                typeof(EventbusSubscribeList),
                typeof(EventbusPublishMessageRecord),
                typeof(EventbusSubscribeMessageRecord),
                typeof(EventbusConfig),
                typeof(EventbusGroupLog));

            // CodeFirst 部分版本不会创建非唯一索引，按实体索引定义补齐
            var prefix = _eventbusOptions.Value.Prefix;
            EnsureIndex($"{prefix}_eventbus_register_list", "idx_group_code", false, "group_code");
            EnsureIndex($"{prefix}_eventbus_subscribe_list", "idx_event_name", false, "client_id", "event_name");
            EnsureIndex($"{prefix}_eventbus_publish_message_record", "idx_event_name", false, "event_name", "created_time");
            EnsureIndex($"{prefix}_eventbus_publish_message_record", "idx_event_id", true, "event_id");
            EnsureIndex($"{prefix}_eventbus_publish_message_record", "idx_consume", false, "status", "event_code", "created_time");
            EnsureIndex($"{prefix}_eventbus_publish_message_record", "idx_retry", false, "status", "next_retry_time");
            EnsureIndex($"{prefix}_eventbus_subscribe_message_record", "idx_event_id", false, "event_id", "event_name", "created_time");

            await EnsureDefaultGroupAsync();
            _logger.LogDebug("初始化数据表完成");

            // // 初始化topic
            // var topicName = $"{_eventbusOptions.Value.TopicPrefix}_test";
            // var res = await _kafkaConsumerClient.CreateTopics(new List<string>() { topicName });
            // _logger.LogDebug($"初始化消息topic：【{topicName}】，结果：" + res);
        }

        /// <summary>
        /// 确保连接串中的数据库存在，不存在则创建（utf8mb4）
        /// </summary>
        private void EnsureDatabase()
        {
            try
            {
                // SqlSugar 会根据连接串中的 Database 自动 CREATE DATABASE IF NOT EXISTS
                _db.DbMaintenance.CreateDatabase();
                _logger.LogDebug("数据库检查/创建完成");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "自动创建数据库失败，请确认数据库已存在或账号具有创建权限");
            }
        }

        private void EnsureIndex(string tableName, string indexName, bool isUnique, params string[] columns)
        {
            if (!_db.DbMaintenance.GetIndexList(tableName).Contains(indexName))
            {
                _db.DbMaintenance.CreateIndex(tableName, columns, indexName, isUnique);
                _logger.LogDebug($"创建索引：{tableName}.{indexName}");
            }
        }

        /// <summary>
        /// 确保内置默认事件分组存在且标记为不可删除
        /// </summary>
        private async Task EnsureDefaultGroupAsync()
        {
            const string defaultGroupCode = "default";
            var group = await _db.Queryable<EventbusGroup>()
                .Where(x => x.GroupCode == defaultGroupCode)
                .FirstAsync();
            if (group == null)
            {
                await _db.Insertable(new EventbusGroup
                {
                    Id = IdGenerateExtension.NewSequentialGuid(),
                    GroupCode = defaultGroupCode,
                    GroupName = "默认",
                    Sort = 0,
                    IsBuiltIn = true,
                    CreatedBy = "system",
                    CreatedName = "system",
                    CreatedTime = DateTime.Now,
                    Remark = "系统内置事件分组，不可删除",
                }).ExecuteCommandAsync();
                _logger.LogInformation("已创建内置事件分组：default（默认）");
            }
            else if (group.IsBuiltIn != true)
            {
                await _db.Updateable<EventbusGroup>()
                    .SetColumns(x => x.IsBuiltIn == true)
                    .Where(x=>x.Id == group.Id)
                    .ExecuteCommandAsync();
                _logger.LogInformation("已将事件分组 default 标记为内置");
            }
        }
    }
}
