# 技术架构

本文档描述 `DotNetCore.EventBus` 的技术架构、内部流转与实现约束。项目功能与使用方式见 [README.md](../README.md)。

## 架构图

![EventBus 架构图](eventbus-architecture.png)

---

## 技术栈

| 分类 | 技术 |
| --- | --- |
| 运行时 | .NET 8 / ASP.NET Core MVC / BackgroundService |
| ORM / 数据库 | SqlSugarCore、MySQL（Dapper 辅助） |
| 缓存 / 队列 | Redis（StackExchange.Redis，支持 Redis 队列模式）、Kafka（Confluent.Kafka，支持 Kafka 队列模式） |
| HTTP | Flurl.Http |
| 序列化 | System.Text.Json |

> 当前内置可用消费者：**Default（数据库队列，原子认领）**、**Redis（Redis 队列，数据库 + Redis 双写）** 与 **Kafka（Kafka 队列，数据库 + Kafka 双写）**。管理后台为可选的 `DotNetCore.EventBus.Dashboard` Razor 类库，按需通过 `AddEventBusDashboard` + `UseDashboard` 集成到任意 ASP.NET Core MVC 宿主。

---

## 解决方案结构

```
EventBus
├─ src
│  ├─ DotNetCore.EventBus                  # 核心：Host、消费者调度、处理器、表初始化、DI 扩展
│  │  ├─ Host/GroupConsumerReconcileService.cs # 分组消费对账（按落库状态运行/停止）
│  │  ├─ Host/GroupConsumerManager.cs      # 分组消费任务管理、运行状态、日志入库
│  │  ├─ Host/Processor/DefaultProcessor.cs# 调用订阅方回调、鉴权/加签、写消费记录
│  │  ├─ MysqlInitialization.cs            # CodeFirst 初始化表结构
│  │  └─ ServiceCollectionExtensions.cs    # AddEventBus(...)
│  ├─ DotNetCore.EventBus.Infrastructure   # 实体、DTO、ViewModel、Options、加密、ID、Redis、SqlSugar 等
│  ├─ DotNetCore.EventBus.Default          # 默认数据库消费者（原子认领未处理消息）
│  ├─ DotNetCore.EventBus.Redis            # Redis 队列实现（生产者双写入队；消费者 RPOPLPUSH 领取 + LREM 确认）
│  ├─ DotNetCore.EventBus.Kafka            # Kafka 队列实现（生产者写 Topic；消费者按分组独立消费组 + 手动提交 offset）
│  └─ DotNetCore.EventBus.Dashboard        # 管理后台 Razor 类库（控制器、视图、认证与异常处理）
├─ samples
│  └─ Samples.DotNetCore.EventBus          # 集成入口示例（宿主 Program / 配置 / 认证）
├─ DotNetCore.EventBus.sln
└─ README.md
```

---

## 消息流转

1. **事件注册**：在「事件分组」下注册事件（EventCode / EventName / EventParams）。
2. **事件订阅**：应用订阅事件，配置回调地址与鉴权方式。
3. **发布消息**：写入 `EventbusPublishMessageRecord`（状态 `未处理`）。
   - **Default 模式**：只写数据库。
   - **Redis 模式**：写数据库成功后，再向 Redis 队列 `{Prefix}:EventBus:Queue:{GroupCode}` 写入一条消息（双写）。
   - **Kafka 模式**：写数据库成功后，再向 Kafka Topic `{Prefix}_{EventCode}` 写入一条消息（双写）。
4. **分组消费**：手动启动某个分组后，消费者按该分组下的事件编码拉取消息。
   - **Default 模式**：轮询数据库，通过 `claim_token` / `claim_expire_time` 原子认领未处理消息，多实例不会重复消费。
   - **Redis 模式**：通过 `RPOPLPUSH` 从 Redis 队列原子领取到处理中列表，处理完成后 `LREM` 确认。
   - **Kafka 模式**：每个分组使用独立消费者组 `{Prefix}-{GroupId}-{GroupCode}`，订阅该分组下的事件 Topic；处理完成后手动提交 offset。
5. **执行订阅事件API**：`DefaultProcessor` 找到该事件的所有订阅应用，按鉴权方式调用其订阅事件的 API，并记录 `EventbusSubscribeMessageRecord`（请求/响应/耗时/状态）。
6. **状态更新**：汇总订阅执行结果，更新数据库发布消息的状态（成功/失败）。三种模式最终都会回写数据库消息记录。

消费任务的运行状态以数据库中分组的 `IsRunning` 为准：手动启动后落库，服务重启后会自动恢复运行；订阅事件变化时会自动重启对应消费任务。

---

## 队列模式（Provider）

通过 `EventBus:Provider` 选择，三种模式相互独立：

| 模式 | Provider | 发布 | 消费 | 依赖 |
| --- | --- | --- | --- | --- |
| 数据库队列（默认） | `Default` | 只写数据库 | 轮询数据库 + `claim_token` 原子认领 | MySQL |
| Redis 队列 | `Redis` | 写数据库 + 写 Redis 队列（双写） | `RPOPLPUSH` 领取 + `LREM` 确认 | MySQL + Redis |
| Kafka 队列 | `Kafka` | 写数据库 + 写 Kafka Topic（双写） | 分组独立消费组 + 手动提交 offset | MySQL + Kafka |

- Redis 队列键：`{Prefix}:EventBus:Queue:{GroupCode}`；处理中列表：`{Prefix}:EventBus:Processing:{GroupCode}:{InstanceId}`。
- Kafka Topic：`{Prefix}_{EventCode}`；消费者组：`{Prefix}-{GroupId}-{GroupCode}`（`GroupId` 由 `Kafka:GroupId` 配置）。
- 队列消息体统一为 `QueueMessage`（包含 `Version`、`EventId`、`EventCode`、`EventData`）；生产者写入 `EventBus:MessageVersion`，消费端接受 `1 ~ EventBus:MessageVersion` 的消息，高版本消息会被跳过并记录告警。
- 三种模式最终都会调用 `DefaultProcessor` 更新数据库发布消息状态。
- Redis 模式下若数据库写入成功但 Redis 入队失败，消息会保留为未处理，可在「消息列表」点击“重试”重新入队。
- Kafka 模式下若数据库写入成功但 Kafka 发送失败，消息同样保留为未处理，可在「消息列表」点击“重试”重新入队。
- **Default 模式无需 Redis**：未配置 `Redis:ConnectionString` 时会自动使用空 Redis 实现，可完全无 Redis 运行。

---

## 数据表（自动加前缀）

表名由 `EventBus:Prefix` + `_` + 实体表名组成（例如 `net_eventbus_group`），启动时通过 SqlSugar `CodeFirst.InitTables` 自动建表/加列：

| 表/实体 | 说明 |
| --- | --- |
| `eventbus_group` | 事件分组（含运行状态 `is_running`、内置标记 `is_built_in`）；初始化时自动创建编码 `default`、名称「默认」的内置分组，不可删除且编码不可修改 |
| `eventbus_register_list` | 事件注册 |
| `eventbus_subscribe_list` | 事件订阅 |
| `eventbus_publish_message_record` | 发布消息记录（含 `claim_token` / `claim_expire_time` 认领字段、执行事件分组 `group_code` / `group_name`） |
| `eventbus_subscribe_message_record` | 订阅应用消费执行记录（含 `elapsed_ms` 耗时） |
| `eventbus_group_log` | 分组消费运行日志（含事件ID） |
| `eventbus_config` | 系统配置 |
| `applications` | 应用（ClientId/ClientSecret） |

---

## 消费与日志说明

- **手动启动**：分组消费需在「事件分组」页手动启动；启动状态写入数据库，服务重启后自动恢复。
- **动态生效**：分组/订阅事件发生变更时，运行中的分组会自动使用新的 topic 列表重启消费。
- **运行日志**：分组的启动/停止、消息处理结果、订阅应用执行情况、异常等写入 `eventbus_group_log`，可在「运行日志」页查看（含事件ID高亮与复制）。
- **耗时统计**：每个订阅应用的回调执行耗时记录在 `eventbus_subscribe_message_record.elapsed_ms`，用于平均耗时与耗时 TOP20 统计（按事件编码分组取最大/平均耗时，历史无耗时数据的记录不参与统计）。
- **自动重试**：消息处理失败后按 `RetryIntervals` 配置的间隔（分钟）自动重试，间隔数量即重试次数（如 `5,10,30` 表示最多重试 3 次）；重试时间写入 `next_retry_time`，由后台服务到点重新投递（Default 模式重置为未处理、Redis 模式重新入队），重试次数用尽后保持失败状态，可在消息列表手动重试。
- **多实例部署**：
  - **Default 模式**：多实例可同时消费同一分组，依靠数据库 `claim_token` / `claim_expire_time` 原子认领，同一条消息只会被一个实例处理；过期认领可被重新抢占。
  - **Redis 模式**：多实例从同一 Redis 队列通过 `RPOPLPUSH` 竞争领取，同一条消息只会被一个实例领取；处理完成后 `LREM` 确认。
  - **Kafka 模式**：同一分组使用相同消费者组，Kafka 自动在实例间分配分区；分区数决定最大并行消费实例数。

---

## 备注

- 表结构与新增字段由 `AddEventBus` 注册的启动初始化服务调用 `MysqlInitialization` 中的 `CodeFirst.InitTables` 自动同步。
- 消息幂等依赖事件ID（`event_id` 唯一索引）与订阅执行记录的去重判断。
- Redis 队列消费使用「队列 + 处理中列表 + LREM 确认」；若实例在处理中途崩溃，消息会残留在处理中列表，需要人工/后续补偿机制处理。
- Kafka 队列消费关闭自动提交，消息处理完成后手动提交 offset；实例异常退出时会从上次已提交 offset 继续消费，可能产生重复投递，需依赖事件ID幂等。
- 项目暂无单元测试工程。
