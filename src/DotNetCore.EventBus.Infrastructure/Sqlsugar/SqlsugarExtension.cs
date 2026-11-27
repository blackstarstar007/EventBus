using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SqlSugar;

namespace DotNetCore.EventBus.Infrastructure.Sqlsugar
{
    public static class SqlsugarExtension
    {
        /// <summary>
        /// mysql多数据库配置连接
        /// </summary>
        /// <param name="services"></param>
        /// <param name="configuration"></param>
        public static void AddSqlsugar(this IServiceCollection services, IConfiguration configuration)
        {
            var provider = services.BuildServiceProvider();
            var logger = provider.GetRequiredService<ILogger<ISqlSugarClient>>();
            var confList = new List<ConnectionConfig>();
            var dbConnectionString = configuration.GetSection("Mysql:ConnectionString").Get<string>();
            // 读取配置
            var tablePrefix = configuration["EventBus:TopicPrefix"] ?? "";
            // 业务主库
            var connConfig1 = new ConnectionConfig()
            {
                ConfigId = "Eventbus",
                DbType = DbType.MySql,
                ConnectionString = dbConnectionString,
                IsAutoCloseConnection = true,
                ConfigureExternalServices = new ConfigureExternalServices()
                {
                    EntityNameService = (type, entity) =>
                    {
                        if (!string.IsNullOrWhiteSpace(tablePrefix))
                        {
                            entity.DbTableName = tablePrefix + "_" + entity.DbTableName;
                        }
                    }
                }
            };
            confList.Add(connConfig1);

            var implementationInstance = new SqlSugarScope(confList, delegate (SqlSugarClient db)
            {
                foreach (ConnectionConfig connectionConfig in confList)
                {
                    SqlSugarScopeProvider connectionScope = db.GetConnectionScope(connectionConfig.ConfigId);
                    // 原db.Aop.OnLogExecuted的逻辑需要移到每个connectionScope中
                    connectionScope.Aop.OnLogExecuted = (sql, p) =>
                    {
                        // 执行时间超过3秒
                        if (connectionScope.Ado.SqlExecutionTime.TotalSeconds > 3)
                        {
                            var sqlStack = new
                            {
                                id = "slowSql",
                                exceTime = "总毫秒数：" + connectionScope.Ado.SqlExecutionTime.TotalMilliseconds,
                                exeSql = sql,
                                sqlPars = string.Join(",", p.Select(x => x.ParameterName + "=" + x.Value))
                            };
                            logger.LogInformation("sql执行超过1S，执行信息：{@sqlStack}", sqlStack);
                        }
                    };
                }
            });
            services.AddSingleton((ISqlSugarClient)implementationInstance);
        }
    }
}
