# 事件总线流程图

> 基于当前代码实现绘制：支持 `Default`（数据库队列）与 `Redis`（Redis 队列）两种模式，缓存统一使用内存缓存。

## 1. 总体组件

```mermaid
flowchart LR
    Publisher["业务系统 / 管理后台"] --> Producer["IQueueProducer"]
    Producer --> DefaultQ["数据库队列<br/>Default 模式"]
    Producer --> RedisQ["Redis 队列<br/>Redis 模式"]
    DefaultQ --> Consumer["IQueueConsumer"]
    RedisQ --> Consumer
    Consumer --> Processor["DefaultProcessor"]
    Processor --> Subscriber["订阅方回调 API"]
    Processor --> DB[("MySQL")]
    Consumer --> DB
    Retry["RetryDispatchService"] --> Producer
    Reconcile["GroupConsumerReconcileService"] --> Manager["GroupConsumerManager"]
    Manager --> Consumer
    Cache["MemoryCacheService"] --> Processor
```

## 2. 发布流程

```mermaid
flowchart TD
    A["发布入口：API / 管理后台"] --> B["校验事件与参数"]
    B --> C["写入发布记录<br/>status=Unprocessed<br/>event_id 唯一"]
    C --> D{"EventBus:Provider"}
    D -->|Default| E["数据库即队列，无需外部写入"]
    D -->|Redis| F["LPUSH 到 Redis 队列<br/>prefix:EventBus:Queue:groupCode"]
    E --> G["等待消费"]
    F --> G
```

## 3. 消费与处理流程

```mermaid
flowchart TD
    Start["GroupConsumerManager 消费循环"] --> Consume["IQueueConsumer.Consume(groupCode, topics)"]
    Consume --> Mode{"Provider"}
    Mode -->|Default| Claim["查询未处理且未被有效认领的消息<br/>条件更新 claim_token / claim_expire_time 原子认领"]
    Mode -->|Redis| Pop["RPOPLPUSH 到实例处理中列表"]
    Claim --> Results["返回 ConsumerResult 列表"]
    Pop --> Results
    Results --> Loop["逐条：DefaultProcessor.ProcessAsync"]
    Loop --> Subs["按 eventCode 查询订阅列表"]
    Subs --> Each["遍历订阅方"]
    Each --> Done{"该订阅方已成功执行？"}
    Done -->|是| Each
    Done -->|否| Auth{"认证方式"}
    Auth -->|OAuth2| Token["获取 Token（内存缓存）"]
    Auth -->|SignMd5| Sign["用 ClientSecret 计算签名"]
    Token --> Call["POST 回调 ApiUrl"]
    Sign --> Call
    Call --> Record["写订阅执行记录<br/>状态 / 响应 / 耗时"]
    Record --> Log["写分组运行日志"]
    Log --> Each
    Each --> Summary["统计成功订阅数"]
    Summary --> AllOk{"是否全部成功？"}
    AllOk -->|是| Success["更新发布记录 Successed<br/>NextRetryTime=null"]
    AllOk -->|否| Fail["更新发布记录 Failed<br/>按 RetryIntervals 计算 NextRetryTime"]
    Success --> Commit["Commit：Redis LREM 移出处理中列表"]
    Fail --> Commit
```

## 4. 失败重试流程

```mermaid
flowchart TD
    R1["RetryDispatchService 每 30 秒"] --> R2["扫描 Failed 且到达 NextRetryTime 的记录"]
    R2 --> R3{"存在到期记录？"}
    R3 -->|否| R1
    R3 -->|是| R4["原子抢占：更新为 Unprocessed<br/>清空认领，NextRetryTime=null，TryCount+1"]
    R4 --> R5{"抢占成功？"}
    R5 -->|否| R1
    R5 -->|是| R6{"Provider"}
    R6 -->|Default| R7["数据库队列：等待重新认领"]
    R6 -->|Redis| R8["重新 LPUSH 到 Redis 队列"]
    R7 --> R9{"投递成功？"}
    R8 --> R9
    R9 -->|是| R10["记录重试日志"]
    R9 -->|否| R11["回退为 Failed<br/>NextRetryTime=now+1 分钟，TryCount 回退"]
```

## 5. 分组消费对账流程

```mermaid
flowchart TD
    C1["GroupConsumerReconcileService 每 10 秒"] --> C2["读取 eventbus_group + eventbus_register_list"]
    C2 --> C3["遍历事件分组"]
    C3 --> C4{"IsRunning？"}
    C4 -->|是| C5{"有注册事件？"}
    C5 -->|否| C6["停止本机消费，IsRunning=false"]
    C5 -->|是| C7["EnsureTopicsAsync<br/>未运行则启动，topic 变化则重启"]
    C4 -->|否| C8{"本机正在运行？"}
    C8 -->|是| C9["停止本机消费"]
    C8 -->|否| C10["忽略"]
    C3 --> C11{"本机运行中但数据库已删除？"}
    C11 -->|是| C12["停止该分组消费"]
```

## 6. 关键状态与配置

| 名称 | 说明 |
| --- | --- |
| `Status` | 发布消息状态：`0` 未处理、`1` 处理成功、`2` 处理失败 |
| `TryCount` | 已重试次数（首次处理与成功为 `0`，每发起一次重试 +1） |
| `NextRetryTime` | 下次重试时间，为空表示不再重试 |
| `ClaimToken` / `ClaimExpireTime` | Default 模式多实例原子认领字段，过期后可被重新认领 |
| `EventBus:Provider` | 队列模式：`Default`（数据库队列）、`Redis`（Redis 队列） |
| `EventBus:Prefix` | 表名前缀，同时作为 Redis Key 前缀 |
| `EventBus:RetryIntervals` | 重试间隔（分钟，逗号分隔），数量即重试次数，如 `5,10,30` |
| `EventBus:ValidateSign` | 是否校验发布消息签名 |
