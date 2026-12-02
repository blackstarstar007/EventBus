# DotNetCore.EventBus

一个基于 **ASP.NET Core + SqlSugar(MySQL)** 的事件总线（Event Bus）实现，提供事件的注册、订阅、发布、消费以及一套可视化的管理后台。

核心思路：**分组（Group）→ 事件注册（Register）→ 事件订阅（Subscribe）→ 发布消息（Publish）→ 分应用消费（Consume）**。消息消费支持手动启动/停止、运行状态落库、运行日志入库，并可在后台页面查看统计与运行情况。

---

## 功能特性

- **事件分组管理**：分组的增删改查、手动启动/停止消费、运行状态落库、运行日志（落库并按轮询刷新展示）。
- **事件注册管理**：事件编码/名称/参数维护；支持「获取参数签名」，可视化展示 MD5 签名参数拼接过程。
- **事件订阅管理**：按分组订阅事件，配置回调 API、鉴权方式（OAuth2 / SignMd5）、超时与 Token 缓存。
- **消息发布**：支持从消息列表或注册事件列表发布消息；支持业务编号（BizNo）、事件数据 JSON 查看/复制。
- **消费执行记录**：记录每个订阅应用的请求地址、请求参数、响应状态、响应内容、执行耗时。
- **总览仪表盘**：分组/注册/订阅/发布/待消费/消费等统计卡片，生产/消费趋势图，失败最多事件 TOP50，耗时最长执行 TOP50。
- **应用管理**：维护 ClientId / ClientSecret，供签名与 OAuth2 使用。
- **系统配置**：Provider、前缀、重试等配置项管理。
- **HTTP API**：除管理后台外，还提供事件注册/订阅/发布/查询等接口（`EventBusController`）。

---

## 技术栈

| 分类 | 技术 |
| --- | --- |
| 运行时 | .NET 8 / ASP.NET Core MVC / BackgroundService |
| ORM / 数据库 | SqlSugarCore、MySQL（Dapper 辅助） |
| 缓存 | Redis（StackExchange.Redis） |
| HTTP | Flurl.Http（回调投递） |
| 序列化 | System.Text.Json |
| 其他 | FluentValidation、Prometheus、Autofac/AspectCore、Snowflake/ShortId |

> `DotNetCore.EventBus.Redis`、`DotNetCore.EventBus.Kafka`、`DotNetCore.EventBus.Dashboard` 目前为占位工程，尚未实现具体 Provider；当前内置可用的是 **Default（基于数据库轮询）** 消费者。

---

## 解决方案结构

```
EventBus
├─ src
│  ├─ DotNetCore.EventBus                  # 核心：Host、消费者调度、处理器、表初始化、DI 扩展
│  │  ├─ Host/MonitorService.cs            # 分组消费对账（按落库状态运行/停止）
│  │  ├─ Host/GroupConsumerManager.cs      # 分组消费任务管理、运行状态、日志入库
│  │  ├─ Host/Processor/DefaultProcessor.cs# 调用订阅方回调、鉴权/加签、写消费记录
│  │  ├─ MysqlInitialization.cs            # CodeFirst 初始化表结构
│  │  └─ ServiceCollectionExtensions.cs    # AddEventBus(...)
│  ├─ DotNetCore.EventBus.Infrastructure   # 实体、DTO、ViewModel、Options、加密、ID、Redis、SqlSugar 等
│  ├─ DotNetCore.EventBus.Default          # 默认消费者（从数据库拉取未处理消息）
│  ├─ DotNetCore.EventBus.Redis            # 占位
│  ├─ DotNetCore.EventBus.Kafka            # 占位
│  └─ DotNetCore.EventBus.Dashboard        # 占位
├─ samples
│  └─ Samples.DotNetCore.EventBus          # 管理后台 + HTTP API 示例（ASP.NET Core MVC）
│     ├─ Controllers                       # Home / EventGroup / EventRegister / EventSubscribe / EventMessage / Application / EventbusConfig / EventBus
│     └─ Views                             # 对应 Razor 页面
├─ DotNetCore.EventBus.sln
└─ README.md
```

---

## 消息流转

1. **事件注册**：在「事件分组」下注册事件（EventCode / EventName / EventParams）。
2. **事件订阅**：应用订阅事件，配置回调地址与鉴权方式。
3. **发布消息**：写入 `EventbusPublishMessageRecord`（状态 `未处理`）。
4. **分组消费**：手动启动某个分组后，消费者按该分组下的事件编码从消息记录中拉取未处理消息。
5. **回调投递**：`DefaultProcessor` 找到该事件的所有订阅应用，按鉴权方式调用其回调 API，并记录 `EventbusSubscribeMessageRecord`（请求/响应/耗时/状态）。
6. **状态更新**：汇总订阅执行结果，更新发布消息的状态（成功/失败）。

消费任务的运行状态以数据库中分组的 `IsRunning` 为准：手动启动后落库，服务重启后会自动恢复运行；订阅事件变化时会自动重启对应消费任务。

---

## 数据表（自动加前缀）

表名由 `EventBus:Prefix` + `_` + 实体表名组成（例如 `net_eventbus_group`），启动时通过 SqlSugar `CodeFirst.InitTables` 自动建表/加列：

| 表/实体 | 说明 |
| --- | --- |
| `eventbus_group` | 事件分组（含运行状态 `is_running`） |
| `eventbus_register_list` | 事件注册 |
| `eventbus_subscribe_list` | 事件订阅 |
| `eventbus_publish_message_record` | 发布消息记录 |
| `eventbus_subscribe_message_record` | 订阅应用消费执行记录（含 `elapsed_ms` 耗时） |
| `eventbus_group_log` | 分组消费运行日志（含事件ID） |
| `eventbus_config` | 系统配置 |
| `applications` | 应用（ClientId/ClientSecret） |

---

## 快速开始

### 1. 环境要求

- .NET 8 SDK
- MySQL 8.x
- Redis（可选，用于 Token/订阅缓存）

### 2. 配置

编辑 `samples/Samples.DotNetCore.EventBus/appsettings.Development.json`：

```json
{
  "Mysql": {
    "ConnectionString": "Server=127.0.0.1;Database=test_eventbus;User=root;Password=******;SSL Mode=None;"
  },
  "Redis": {
    "ConnectionString": "127.0.0.1:6379,abortConnect=false"
  },
  "EventBus": {
    "Provider": "Default",
    "Prefix": "net",
    "RetryCount": 3,
    "RetryInterval": 300
  }
}
```

| 配置项 | 说明 |
| --- | --- |
| `EventBus:Provider` | 消费者实现：`Default`（默认，数据库轮询）；`Redis`/`Kafka` 暂未实现 |
| `EventBus:Prefix` | 表名前缀，同时用于 topic 前缀 |
| `EventBus:RetryCount` / `RetryInterval` | 重试次数 / 重试间隔（秒） |
| `Mysql:ConnectionString` | MySQL 连接串 |
| `Redis:ConnectionString` | Redis 连接串 |

### 3. 构建与运行

```bash
# 还原依赖
dotnet restore DotNetCore.EventBus.sln

# 构建
dotnet build DotNetCore.EventBus.sln

# 运行示例（首次启动会自动初始化数据库表）
dotnet run --project samples/Samples.DotNetCore.EventBus
```

启动后访问控制台输出的地址，默认进入「总概览」页面。

---

## 管理后台页面

| 菜单 | 路由 | 说明 |
| --- | --- | --- |
| 总概览 | `/Home/Index` | 统计卡片、生产/消费趋势图、失败 TOP50、耗时 TOP50 |
| 事件分组 | `/EventGroup/Index` | 分组增删改查、启动/停止消费、运行状态、运行日志 |
| 事件注册 | `/EventRegister/Index` | 注册事件、发布消息、参数签名可视化 |
| 事件订阅 | `/EventSubscribe/Index` | 订阅应用的回调配置 |
| 消息列表 | `/EventMessage/Index` | 发布消息记录、事件数据查看/复制、重试、执行记录 |
| 应用管理 | `/Application/Index` | 应用与密钥管理 |
| 系统配置 | `/EventbusConfig/Index` | Provider 等配置维护 |

---

## 主要 HTTP API

基地址 `/{Controller}/{Action}`，例如 `EventBusController`：

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| POST | `/EventBus/RegisterEventAsync` | 注册事件 |
| POST | `/EventBus/SubscribeAsync` | 订阅事件 |
| POST | `/EventBus/CancelSubscribeAsync` | 取消订阅 |
| POST | `/EventBus/PublishAsync` | 发布消息 |
| GET | `/EventBus/GetRegisterEventListAsync` | 查询注册事件 |
| GET | `/EventBus/GetSubscribeListAsync` | 查询订阅 |
| GET | `/EventBus/GetEventPublishMessageRecordAsync` | 查询发布消息 |
| GET | `/EventBus/GetEventSubscribeMessageRecordAsync` | 查询消费执行记录 |

---

## 消费与日志说明

- **手动启动**：分组消费需在「事件分组」页手动启动；启动状态写入数据库，服务重启后自动恢复。
- **动态生效**：分组/订阅事件发生变更时，运行中的分组会自动使用新的 topic 列表重启消费。
- **运行日志**：分组的启动/停止、消息处理结果、订阅应用执行情况、异常等写入 `eventbus_group_log`，可在「运行日志」页查看（含事件ID高亮与复制）。
- **耗时统计**：每个订阅应用的回调执行耗时记录在 `eventbus_subscribe_message_record.elapsed_ms`，用于平均耗时与耗时 TOP50 统计（历史无耗时数据的记录不参与统计）。
- **多实例部署**：当前运行状态以数据库为准，多个实例会各自消费已启用的分组；如需「同一分组仅由一台实例消费」，需额外引入分布式锁/租约（如 Redis 选主），尚未内置。

---

## 备注

- 表结构与新增字段由 `MysqlInitialization` 中的 `CodeFirst.InitTables` 在启动时自动同步。
- 消息幂等依赖事件ID（`event_id` 唯一索引）与订阅执行记录的去重判断。
- 项目暂无单元测试工程。
