# DotNetCore.EventBus

一个基于 **ASP.NET Core + SqlSugar(MySQL)** 的事件总线（Event Bus）实现，提供事件的注册、订阅、发布、消费以及一套可视化的管理后台。

核心思路：**分组（Group）→ 事件注册（Register）→ 事件订阅（Subscribe）→ 发布消息（Publish）→ 分组并行消费（Consume）**。消息消费支持手动启动/停止、运行状态落库、运行日志入库，并可在后台页面查看统计与运行情况。

> 技术架构、消息流转、队列模式与数据表设计见 [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)。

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

## 相关文档

- [技术架构](docs/ARCHITECTURE.md)：架构图、技术栈、解决方案结构、消息流转、队列模式、数据表、消费与日志说明。
