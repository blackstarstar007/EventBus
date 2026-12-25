# DotNetCore.EventBus

一个基于 **ASP.NET Core + SqlSugar(MySQL)** 的事件总线（Event Bus）实现，提供事件的注册、订阅、发布、消费以及一套可视化的管理后台。

核心思路：**分组（Group）→ 事件注册（Register）→ 事件订阅（Subscribe）→ 发布消息（Publish）→ 分组并行消费（Consume）**。消息消费支持手动启动/停止、运行状态落库、运行日志入库，并可在后台页面查看统计与运行情况。

## 架构图

![EventBus 架构图](docs/eventbus-architecture.png)

---

## 功能特性

- **事件分组管理**：事件分组的增删改查、手动启动/停止消费、运行状态落库、运行日志（落库并按轮询刷新展示）。
- **事件注册管理**：事件编码/名称/参数维护；支持「获取参数签名」，可视化展示 MD5 签名参数拼接过程。
- **事件订阅管理**：按分组订阅事件，配置回调 API、鉴权方式（OAuth2 / SignMd5）、超时与 Token 缓存。
- **消息发布**：支持从消息列表或注册事件列表发布消息；支持业务编号（BizNo）、事件数据 JSON 查看/复制。
- **消费执行记录**：记录每个订阅应用的请求地址、请求参数、响应状态、响应内容、执行耗时。
- **总览仪表盘**：分组/注册/订阅/发布/待消费/消费等统计卡片，生产/消费趋势图，失败最多事件 TOP20，耗时最长执行 TOP20，重试次数最多事件 TOP20，执行次数最多事件 TOP20（均按事件编码分组）。
- **应用管理**：维护 ClientId / ClientSecret，供签名与 OAuth2 使用。
- **系统配置**：Provider、前缀、重试等配置项管理。
- **HTTP API**：除管理后台外，还提供事件注册/订阅/发布/查询等接口（`EventBusController`）。
- **多队列模式**：支持默认数据库队列（`Default`）、Redis 队列（`Redis`，数据库 + Redis 双写）与 Kafka 队列（`Kafka`，数据库 + Kafka 双写），通过 `EventBus:Provider` 独立切换。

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

## 快速开始

### 1. 环境要求

- .NET 8 SDK
- MySQL 8.x
- Redis（可选）：默认数据库模式可不配置；使用 `Provider=Redis` 时必填
- Kafka（可选）：使用 `Provider=Kafka` 时必填，需可访问的 Kafka Broker

### 2. 配置

编辑 `samples/Samples.DotNetCore.EventBus/appsettings.Development.json`。

**默认数据库队列（推荐先跑通这个）**

```json
{
  "Mysql": {
    "ConnectionString": "Server=127.0.0.1;Database=test_eventbus;User=root;Password=******;SSL Mode=None;"
  },
  "EventBus": {
    "Provider": "Default",
    "Prefix": "net",
    "RetryIntervals": "5,10,30"
  }
}
```

> 默认模式不需要 Redis，`Redis:ConnectionString` 可以不配置。

**Redis 队列模式（数据库 + Redis 双写）**

```json
{
  "Mysql": {
    "ConnectionString": "Server=127.0.0.1;Database=test_eventbus;User=root;Password=******;SSL Mode=None;"
  },
  "Redis": {
    "ConnectionString": "127.0.0.1:6379,abortConnect=false"
  },
  "EventBus": {
    "Provider": "Redis",
    "Prefix": "net",
    "RetryIntervals": "5,10,30"
  }
}
```

**Kafka 队列模式（数据库 + Kafka 双写）**

```json
{
  "Mysql": {
    "ConnectionString": "Server=127.0.0.1;Database=test_eventbus;User=root;Password=******;SSL Mode=None;"
  },
  "EventBus": {
    "Provider": "Kafka",
    "Prefix": "net",
    "RetryIntervals": "5,10,30"
  },
  "Kafka": {
    "BootstrapServers": "127.0.0.1:9092",
    "GroupId": "eventbus",
    "TopicPrefix": "net",
    "AutoCreateTopics": true,
    "NumPartitions": 1,
    "ReplicationFactor": 1
  }
}
```

| 配置项 | 说明 |
| --- | --- |
| `EventBus:Provider` | 队列实现：`Default`（默认，数据库队列，原子认领）；`Redis`（Redis 队列，数据库 + Redis 双写）；`Kafka`（Kafka 队列，数据库 + Kafka 双写） |
| `EventBus:Prefix` | 表名前缀，同时用于 Redis 队列键 / Kafka Topic 前缀 |
| `EventBus:MessageVersion` | 队列消息体版本号，默认 `1`；生产者写入该版本，消费端接受 `1 ~ 该版本` 的消息 |
| `EventBus:RetryIntervals` | 重试间隔（分钟，英文逗号分隔），数组长度即重试次数；如 `5,10,30` 表示失败后依次在 5、10、30 分钟后重试，最多重试 3 次。数据库 `eventbus_config` 存在配置时优先使用数据库中的 `retry_interval` |
| `EventBus:ClaimTimeoutSeconds` | 数据库模式消息认领超时时间（秒），默认 120 |
| `Mysql:ConnectionString` | MySQL 连接串（三种模式都必填） |
| `Redis:ConnectionString` | Redis 连接串：默认模式可选，Redis 模式必填 |
| `Kafka:BootstrapServers` | Kafka Broker 地址，多个用英文逗号分隔；Kafka 模式必填 |
| `Kafka:GroupId` | Kafka 消费者组基础名，默认 `eventbus`；实际消费者组为 `{Prefix}-{GroupId}-{GroupCode}` |
| `Kafka:TopicPrefix` | Kafka Topic 前缀；为空时使用 `EventBus:Prefix` |
| `Kafka:AutoCreateTopics` | 是否自动创建 Topic，默认 `true` |
| `Kafka:NumPartitions` | 自动创建 Topic 时的分区数，默认 `1` |
| `Kafka:ReplicationFactor` | 自动创建 Topic 时的副本数，默认 `1` |
| `Kafka:EnableAuth` | 是否启用 Kafka 安全认证（SASL / SSL），默认 `false`；未启用时无需配置认证相关项（`SecurityProtocol` 非 `Plaintext` 时也会自动启用） |
| `Kafka:SecurityProtocol` | 安全协议：`Plaintext` / `Ssl` / `SaslPlaintext` / `SaslSsl`，默认 `Plaintext`（兼容 `PLAINTEXT`、`SSL`、`SASL_PLAINTEXT`、`SASL_SSL` 写法） |
| `Kafka:SaslMechanism` | SASL 机制：`Plain` / `ScramSha256` / `ScramSha512` / `Gssapi`，默认 `Plain`（兼容 `SCRAM-SHA-256`、`SCRAM-SHA-512` 写法） |
| `Kafka:SaslUsername` | SASL 用户名，`Plain` / `Scram*` 认证必填 |
| `Kafka:SaslPassword` | SASL 密码，`Plain` / `Scram*` 认证必填 |
| `Kafka:SslCaLocation` | CA 证书文件路径，`Ssl` / `SaslSsl` 时可选；自签名证书可配置此项或关闭证书校验 |
| `Kafka:SslCertificateLocation` | 客户端证书文件路径，SSL 双向认证时与 `SslKeyLocation` 同时配置 |
| `Kafka:SslKeyLocation` | 客户端私钥文件路径，SSL 双向认证时与 `SslCertificateLocation` 同时配置 |
| `Kafka:SslKeyPassword` | 客户端私钥密码，可选 |
| `Kafka:EnableSslCertificateVerification` | 是否校验服务端证书，默认 `true` |
| `Kafka:SslEndpointIdentificationAlgorithm` | SSL 主机名校验算法：`Https` / `None`，默认 `Https` |
| `Kafka:SaslKerberosServiceName` / `SaslKerberosPrincipal` / `SaslKerberosKeytab` / `SaslKerberosKinitCmd` | GSSAPI（Kerberos）认证可选配置 |

**Kafka 开启 SASL/SCRAM + SSL 认证示例**

```json
{
  "Kafka": {
    "BootstrapServers": "broker1:9093,broker2:9093",
    "EnableAuth": true,
    "SecurityProtocol": "SaslSsl",
    "SaslMechanism": "ScramSha512",
    "SaslUsername": "eventbus",
    "SaslPassword": "******",
    "SslCaLocation": "/etc/kafka/certs/ca.pem",
    "EnableSslCertificateVerification": true,
    "SslEndpointIdentificationAlgorithm": "Https"
  }
}
```

> 生产端、消费端和 Topic 管理客户端共用上述安全配置。默认 `EnableAuth=false` 且 `SecurityProtocol=Plaintext`，无需配置任何认证项；启用 `EnableAuth=true` 或配置非 `Plaintext` 的安全协议时才校验认证配置。若 Broker 使用自签名证书，可配置 `SslCaLocation`，或将 `EnableSslCertificateVerification` 设为 `false`（同时建议将 `SslEndpointIdentificationAlgorithm` 设为 `None` 以跳过主机名校验）。当前暂不支持 OAuthBearer，请使用 PLAIN、SCRAM 或 GSSAPI。

### 3. 构建与运行

```bash
# 还原依赖
dotnet restore DotNetCore.EventBus.sln

# 构建
dotnet build DotNetCore.EventBus.sln

# 运行示例（首次启动会自动初始化数据库表）
dotnet run --project samples/Samples.DotNetCore.EventBus
```

启动后访问 `http://localhost:5000/my-eventbus`（示例配置 `PathMatch="/my-eventbus"`），会自动跳转到「总概览」页面。

### 4. 集成到现有 ASP.NET Core 项目

引用 `DotNetCore.EventBus.Dashboard` 项目或包后，在宿主中按需注册后台并挂载：

```csharp
// 核心事件总线（不含管理后台）
builder.Services.AddEventBus(builder.Configuration);

// 管理后台（可选）
builder.Services.AddEventBusDashboard(builder.Configuration);

var app = builder.Build();

// 管理后台（可选）
app.UseDashboard(opt =>
{
    opt.PathMatch = "/my-eventbus";
});
```

- `AddEventBus` 不依赖、不自动加载 `DotNetCore.EventBus.Dashboard`；不引用该项目的宿主可完全独立运行核心事件总线。
- 管理后台控制器、Razor 视图及静态资源均来自 `DotNetCore.EventBus.Dashboard`，无需在宿主复制页面。
- 数据库表初始化由 `AddEventBus` 注册的后台服务自动执行，无需手动调用初始化方法。
- 宿主自身的控制器不会被挂载前缀接管，可继续使用原有的 `HomeController` 等路由。

### Docker 一键启动（EventBus + MySQL + Redis）

仓库根目录提供 `docker-compose.yml` 与 `.env.example`，默认使用已构建镜像 `registry.cn-hangzhou.aliyuncs.com/blackstarstar007/eventbus:latest`。

```bash
# 1. 准备配置（务必修改密码）
cp .env.example .env

# 2. 一键启动
sudo docker compose up -d

# 3. 查看日志 / 停止
sudo docker compose logs -f eventbus-api
sudo docker compose down

# 4. 只拉取 eventbus-api 的镜像
sudo docker compose pull eventbus-api

# 5. 只重建并启动 eventbus-api
sudo docker compose up -d --force-recreate eventbus-api

# 6. 验证：查看容器状态与启动日志
sudo docker compose ps
sudo docker compose logs -f --tail=100 eventbus-api
```

默认访问 `http://localhost:8080`（端口由 `EVENTBUS_PORT` 控制），登录账号见 `EVENTBUS_USERNAME` / `EVENTBUS_PASSWORD`。

| 环境变量 | 说明 |
| --- | --- |
| `EVENTBUS_PROVIDER` | 队列模式：`Default`（默认数据库模式）、`Redis`（Redis 模式）或 `Kafka`（Kafka 模式） |
| `EVENTBUS_PREFIX` | 表名前缀，同时作为 Redis Key / Kafka Topic 前缀 |
| `EVENTBUS_RETRY_INTERVALS` | 重试间隔（分钟，逗号分隔），数量即重试次数 |
| `MYSQL_*` | MySQL 数据库、账号密码（表结构由程序启动时自动创建） |
| `REDIS_PASSWORD` | Redis 密码，需与 `Redis__ConnectionString` 一致 |
| `KAFKA_BOOTSTRAP_SERVERS` | Kafka 模式必填，指向可访问的 Kafka Broker（编排未内置 Kafka 服务） |
| `APP_CLIENT_SECRET` / `EVENTBUS_USERNAME` / `EVENTBUS_PASSWORD` | 应用密钥与后台登录账号 |

> 配置均通过环境变量注入，可直接修改 `.env` 后 `docker compose up -d` 生效，无需改动镜像内文件。

---

## 管理后台页面

路由统一挂载在 `UseDashboard` 配置的 `PathMatch` 前缀下（示例为 `/my-eventbus`，默认值为 `/eventbus`）：

| 菜单 | 路由 | 说明 |
| --- | --- | --- |
| 总概览 | `/{PathMatch}/Home/Index` | 统计卡片、生产/消费趋势图、失败 TOP20、耗时 TOP20、重试 TOP20、执行次数 TOP20（按事件编码分组） |
| 事件分组 | `/{PathMatch}/EventGroup/Index` | 分组增删改查、启动/停止消费、运行状态、运行日志 |
| 事件注册 | `/{PathMatch}/EventRegister/Index` | 注册事件、发布消息、参数签名可视化 |
| 事件订阅 | `/{PathMatch}/EventSubscribe/Index` | 订阅应用的回调配置 |
| 消息列表 | `/{PathMatch}/EventMessage/Index` | 发布消息记录（含执行队列编码/名称）、事件数据查看/复制、单条与批量重试、执行记录 |
| 应用管理 | `/{PathMatch}/Application/Index` | 应用与密钥管理 |
| 系统配置 | `/{PathMatch}/EventbusConfig/Index` | Provider 等配置维护 |

---

## 主要 HTTP API

基地址 `/{PathMatch}/{Controller}/{Action}`（示例为 `/my-eventbus`），例如 `EventBusController`：

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| POST | `/{PathMatch}/EventBus/RegisterEventAsync` | 注册事件 |
| POST | `/{PathMatch}/EventBus/SubscribeAsync` | 订阅事件 |
| POST | `/{PathMatch}/EventBus/CancelSubscribeAsync` | 取消订阅 |
| GET | `/{PathMatch}/EventBus/GetRegisterEventListAsync` | 查询注册事件 |
| GET | `/{PathMatch}/EventBus/GetSubscribeListAsync` | 查询订阅 |
| GET | `/{PathMatch}/EventBus/GetEventPublishMessageRecordAsync` | 查询发布消息 |
| GET | `/{PathMatch}/EventBus/GetEventSubscribeMessageRecordAsync` | 查询消费执行记录 |

专门面向外部调用方的接口（`EventBusOpenApiController`，匿名访问）：

| 方法 | 路径 | 说明 |
| --- | --- | --- |
| POST | `/{PathMatch}/EventBusOpenApi/PublishAsync` | 发布消息 |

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
