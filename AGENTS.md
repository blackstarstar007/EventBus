# AGENTS.md

> 本文件只定义「如何创建项目、如何组织代码、如何编写接口与生成页面」的约束，不描述具体业务功能。
> 新项目可直接复制本文件作为模板，只需按项目实际调整「技术栈、目录、命令」等基础信息。

## 1. AI 协作总则（必读）

- 动手前先读本文件与 `README.md`，再定位相关源码；不要凭猜测修改。
- 保持最小改动：只改与需求直接相关的文件，不顺手重构、不批量格式化、不重排无关代码。
- 遵循现有风格：优先沿用项目已有的命名、分层、返回结构、数据访问方式与日志格式；冲突时先确认。
- 严禁写入真实密码、密钥、连接串；配置示例统一使用占位符，`.env` 与 `appsettings.Development.json` 中的敏感值不得复制到文档或提交。
- 不编造命令和测试；只执行项目实际存在的构建/测试/检查命令。
- 需求有歧义时先确认，不擅自扩大范围，不擅自新增第三方依赖。
- 新增业务能力必须同时满足第 7 节（后端接口）与第 8 节（前端页面）约束。

## 2. 项目创建约束

### 2.1 解决方案结构（通用模板）

```text
<Solution>
├─ src
│  ├─ <Product>                  # 核心模块：DI 扩展、应用编排、后台任务、启动初始化
│  ├─ <Product>.Infrastructure   # 基础设施：实体、DTO、ViewModel、Options、抽象与公共工具
│  ├─ <Product>.<Provider>       # 可插拔实现：按抽象接口提供具体能力（可选，可有多个）
│  └─ <Product>.<Module>         # 可选：按业务/功能拆分的独立模块
├─ samples
│  └─ Samples.<Product>          # 唯一可运行入口：示例、管理后台或 API 宿主
└─ tests                         # 可选：测试工程（仅在实际需要时创建）
```

| 层次 | 职责 | 依赖方向 |
| --- | --- | --- |
| 示例/宿主层 `samples/*` | 组装入口、控制器、视图、认证、启动配置 | 只能引用 `src` 中的核心与基础设施 |
| 核心层 `<Product>` | 模块 DI 扩展、应用服务/处理器编排、后台任务、初始化 | 可引用基础设施与 Provider 实现 |
| 基础设施层 `<Product>.Infrastructure` | 数据模型、DTO、配置模型、抽象接口、通用组件 | 不引用核心层或示例层 |
| Provider 层 `<Product>.<Provider>` | 队列、存储、缓存、认证等可替换实现 | 只依赖抽象接口与基础设施，不反向依赖核心层 |

- 上述结构是推荐骨架，新项目按实际规模增减工程；原则是“一个工程一类职责、依赖单向、无循环引用”。
- `samples` 只放可运行入口与页面展示，不承载可复用的核心逻辑；`src` 不引用 `samples`。
- 可替换能力必须“接口定义在 Infrastructure/Abstractions，实现在 Provider 工程，注册与切换在 DI 入口按配置完成”。

### 2.2 技术基线

- 所有工程 `TargetFramework` 统一 `net8.0`，开启 `ImplicitUsings`。
- `Nullable` 策略以所在工程现有配置为准；新工程默认开启，若跟随旧工程关闭则保持一致。
- NuGet 包版本固定写死，不使用浮动版本；引入新依赖前先确认现有依赖是否已能满足。
- 公共依赖统一在对应类库的 `.csproj` 中声明，示例项目不重复声明。

### 2.3 依赖注入与配置

- 每个模块提供独立的扩展方法（如 `Add<Module>(this IServiceCollection, IConfiguration)`）负责注册自身依赖，保持 `Program.cs` 精简。
- 配置通过 `IConfiguration` / `IOptions<T>` 读取；配置节模型放 `Options/`，类名以 `Options` 结尾。
- 环境变量使用 `__` 分隔（如 `EventBus__Provider`），不要求容器内改配置文件。
- 长生命周期服务注册为单例或托管服务；避免在单例中捕获作用域服务。

## 3. 目录与文件组织约束

> 以下是推荐的目录骨架，新项目按业务规模增减目录与文件；目录命名保持语义清晰，文件按职责归位。

```text
src/<Product>.Infrastructure/
├─ Models/          # 数据库实体（与表一一对应）
├─ Dto/             # 请求 / 响应对象（Create/Edit/Request/Response/Delete）
├─ ViewModel/       # 页面视图模型（仅页面所需字段）
├─ Options/         # 配置模型
├─ Abstractions/    # 跨模块接口与契约对象
├─ Results/         # 统一返回结构
├─ Filter/          # 异常过滤器 / 业务异常
├─ Paged/           # 分页对象
├─ Enums/           # 枚举（命名空间以实际文件为准，不强行迁移）
└─ <功能模块>/      # 工具扩展（SqlSugar、Redis、Http、Json、ID 等）

samples/Samples.<Product>/
├─ Controllers/     # 页面控制器 + 开放 API 控制器
├─ Views/<Controller>/  # Index / Create / Edit / Detail 等标准页面
├─ Views/Shared/    # _Layout、_Pagination、公共局部视图
├─ Authentication/  # 认证处理器
└─ Options/         # 示例项目配置模型
```

- 文件名与主类型同名；一个文件一个主类型（接口 + 其实现可按现有风格合并，但不得随意堆叠无关类型）。
- 新增实体、DTO、页面均按上表归位，不混放在控制器目录或根目录。
- 视图目录名与控制器名保持一致；页面文件按动作命名。

## 4. 架构与核心流程（抽象模板）

### 4.1 分层职责

```text
调用方 / 浏览器 / 外部系统
        │
        ▼
宿主层（samples：Controllers / Views / Authentication）
        │  参数绑定、鉴权、结果渲染（ResultMessage / View）
        ▼
应用层（核心模块：应用服务 / 处理器 / 后台任务 / 编排）
        │  业务校验、流程编排、事务与幂等
        ▼
基础设施层（实体 / DTO / 抽象接口 / 配置 / 公共组件）
        │
        ├─ 数据访问（ORM / 数据库）
        ├─ 缓存 / 消息队列 / 外部 HTTP（通过 Provider 实现）
        └─ 配置 / 日志 / 工具
```

- 上层依赖下层的抽象，下层不感知上层；具体实现通过接口注入，禁止在业务代码中直接 `new` 基础设施实现。
- 控制器保持薄：只负责参数接收、入口校验、调用应用层、返回统一结果；业务规则放在应用层/处理器。
- 数据模型（实体）只用于持久化，对外统一使用 DTO / Response / ViewModel。

### 4.2 核心请求流程

**开放 API（JSON）**

1. 路由匹配 → 参数绑定到 `XxxRequest` / `XxxCreateRequest` / `XxxEditRequest` 等 DTO。
2. 入口校验（必填、格式、长度、权限）→ 不通过抛业务异常。
3. 调用应用层/处理器；按需访问数据库、缓存、队列、外部接口。
4. 实体投影为 `XxxResponse`（不直接返回实体）。
5. 包装为 `ResultMessage<T>` 返回；异常由统一异常处理转为 `{ code, msg }`。

**管理后台页面（MVC）**

1. `GET` 动作接收查询参数 → 调用同一套查询/业务逻辑 → 返回 `View`（分页模型 / ViewModel）。
2. `POST` 动作接收表单 DTO → 校验 → 执行业务 → 成功 `Redirect("Index")`，失败返回 `View` 或写入 `TempData` / `ViewData` 错误。
3. 视图只渲染模型，不写业务判断与数据库访问。

### 4.3 典型业务写入流程（创建/修改/删除）

1. 校验入参（必填、格式、唯一性）；修改/删除先按 Id 查询记录是否存在。
2. 写入前补齐主键、审计字段与业务默认值；修改仅更新允许修改的字段。
3. 执行持久化并校验影响行数；失败抛业务异常；必要时使用事务保证一致性。
4. 记录写操作日志（包含业务标识）。
5. 返回统一结果（API：`ResultMessage<bool>`；页面：重定向 + 提示）。

### 4.4 扩展与集成流程

- **新增可替换能力**：先在抽象层定义接口 → 在 Provider 工程实现 → 在 DI 扩展中按配置注册 → 业务层只依赖接口。
- **新增业务模块**：实体与表初始化 → DTO → 接口与业务处理 → 页面与菜单 → 构建验证（详见第 9 节）。
- **后台任务/消费者**：继承后台服务或实现消费者接口，必须支持取消、异常隔离与重复执行幂等；多实例场景使用原子条件更新或队列确认机制。
- **启动初始化**：数据库建表、索引补齐、内置数据初始化放在启动初始化逻辑中，保证可重复执行（幂等）。

## 5. 通用编码约束

### 5.1 C# 风格

- 类型、方法、属性使用 `PascalCase`；私有字段使用 `_camelCase`；局部变量使用 `camelCase`。
- 异步方法统一 `Async` 后缀，后台服务、队列、数据库访问等路径必须透传 `CancellationToken`。
- 公共类与公共成员写中文 XML 文档注释（`/// <summary>`）；日志与用户可见消息以中文为主。
- 文件编码 UTF-8；不提交调试代码、注释掉的旧实现、临时测试代码。
- 时间字段使用 `DateTime.Now`；主键统一使用项目已有的 ID 生成方法（如 `IdGenerateExtension.NewSequentialGuid()`），不各自实现。
- 逻辑分层：控制器只做参数接收、校验、调度与返回；复杂业务下沉到服务/处理器；视图只做渲染，不写业务逻辑与数据库查询。

### 5.2 返回与异常

- JSON 接口统一返回 `ResultMessage<T>`：成功使用 `result.SetSuccess(data)`（`Code = "success"`、`Msg = "ok"`）；失败不手工拼错误对象，统一抛业务异常（如 `BusOperationException("中文错误信息")`）。
- 业务校验失败、记录不存在、重复提交等均抛业务异常；只有在统一异常处理已注册时才能依赖异常自动转 JSON。新建项目必须在 `Program.cs` 中注册全局异常处理，保证异常返回 `{ code, msg }`。
- 不向接口调用方暴露堆栈、SQL、连接串、密钥等内部信息。
- 参数校验在接口入口完成，不依赖前端校验保证数据正确。

### 5.3 日志

- 使用 `ILogger<T>` 结构化日志占位符（如 `_logger.LogInformation("...{Id}", id)`），不要手工字符串拼接敏感值。
- 写操作（创建/修改/删除）与后台任务关键节点必须记录日志；异常日志必须包含可定位的业务标识（如 Id、编码）。
- 日志前缀与现有风格保持一致，便于按模块检索。

## 6. 数据访问约束（SqlSugar）

- 实体使用 `[SugarTable("snake_case")]`、`[SugarColumn(ColumnName = "snake_case", ...)]`、`[SugarIndex(...)]`；表名与列名统一 snake_case。
- 字符串主键 `Length = 50`，`IsPrimaryKey = true`；大文本字段声明 `ColumnDataType = "text"`；可空字段显式标记 `IsNullable`。
- 实体包含审计字段：`created_by`、`created_name`、`created_time`（修改场景增加 `modified_by`、`modified_name`、`modified_time`）；新建时赋值创建字段，修改时赋值修改字段。
- 表名前缀由配置统一拼接，不在实体名中手工加前缀。
- 表结构变更必须同步到启动初始化逻辑（`CodeFirst.InitTables` 登记实体）；非唯一索引在初始化逻辑中显式补齐。
- 长生命周期组件（单例、后台服务、处理器、消费者）访问数据库时使用 `CopyNew()`，不复用单次查询的客户端；同一个业务流程内保持一致。
- 查询统一使用 SqlSugar 表达式：动态条件用 `WhereIF`，列表投影用 `Select` 映射到 Response，排序与分页使用 `ToPageListAsync`；禁止拼接原始 SQL（确需时先说明原因）。
- 统一分页写法：`RefAsync<int> total` 接收总数，结果包装为 `Page<T>`（页面使用 `PaginationViewModel<T>`）。
- 禁止把数据库实体直接作为接口返回或表单入参；必须通过 DTO 投影，Response 不包含密码、密钥、Token 等敏感字段。
- 唯一性约束（编码、名称、组合键等）必须在写入前查重并返回明确中文提示。
- 修改、删除前必须先查询记录是否存在；不存在时抛业务异常。涉及内置/系统数据的，按实体标记禁止编辑或删除。
- 多表写入或状态联动操作应保证一致性，必要时使用事务；并发抢占类逻辑必须使用条件更新保证原子性。

## 7. 后端接口约束

### 7.1 每个业务服务必须提供的五个能力

| 能力 | 开放 API（JSON） | MVC 页面动作 | 入参 | 返回 |
| --- | --- | --- | --- | --- |
| 创建 | `[HttpPost("CreateAsync")]` | `GET Create` + `POST Create([FromForm])` | `XxxCreateRequest` | API：`ResultMessage<bool>`；页面：`View` / `Redirect("Index")` |
| 修改 | `[HttpPost("EditAsync")]` | `GET Edit?id=` + `POST Edit([FromForm])` | `XxxEditRequest` | API：`ResultMessage<bool>`；页面：`View` / `Redirect("Index")` |
| 删除 | `[HttpPost("DeleteAsync")]` | `POST Delete(string id)` | `XxxDeleteRequest` / `id` | API：`ResultMessage<bool>`；页面：`Redirect("Index")` |
| 分页查询 | `[HttpGet("GetPageAsync")]` | `GET Index(XxxRequest)` | `XxxRequest`（继承 `BasePaging`） | API：`ResultMessage<Page<XxxResponse>>`；页面：`View(分页 ViewModel)` |
| 查询单个 | `[HttpGet("GetDetailAsync")]` | `GET Detail(string id)` | `id` | API：`ResultMessage<XxxResponse>`；页面：`View(Response/ViewModel)` |

- 除只读或明确不需要写操作的业务外，新增业务服务必须完整实现以上五项，缺一不可。
- 开放 API 控制器使用 `[Route("[controller]")]` + 显式 `[HttpGet("...")]` / `[HttpPost("...")]`；页面控制器同样使用 `[Route("[controller]")]`。
- 开放 API 控制器（如对外接口）可按需标记 `[AllowAnonymous]`；管理后台页面控制器默认走认证。
- 已存在的历史接口不强制改名；新增接口按本节标准执行。

### 7.2 DTO 对象定义约束

所有业务对象必须在 `Infrastructure/Dto` 下定义以下 DTO，禁止复用实体或匿名对象替代：

| DTO | 用途 | 字段约束 |
| --- | --- | --- |
| `XxxCreateRequest` | 新增入参 | 只含可创建业务字段；不含 `Id`、审计字段；必填字段必须有校验 |
| `XxxEditRequest` | 修改入参 | 必须含 `Id`；只含允许修改的字段，不可变字段不得传入或忽略 |
| `XxxRequest` | 分页查询入参 | 继承 `BasePaging`（`PageIndex = 1`、`PageSize = 10`）；每个筛选项为空时忽略 |
| `XxxResponse` | 列表/详情/接口返回 | 含 `Id`、展示字段、必要的审计字段；不返回敏感字段 |
| `XxxDeleteRequest` | 删除入参（API） | 含 `Id`，必填；页面 `Delete` 可直接接收 `id` |

- DTO 命名统一使用 `{业务对象}` 前缀 + 上述后缀；同一业务对象不同类型的 DTO 不合并。
- 若列表与详情字段差异较大，可额外定义 `XxxDetailResponse`，但必须保持命名与用途清晰。
- 所有 DTO 类与属性必须写中文 XML 注释；属性命名使用 PascalCase，布尔值用 `IsXxx`，时间字段用 `XxxTime`。
- 每个表单字段的 `name` 必须与 DTO 属性名完全一致；DTO 字段改名或增删时，必须同步页面与接口。
- 不引入新的校验框架（如 FluentValidation / DataAnnotations 自动校验）除非需求明确；默认在接口入口手工校验并抛业务异常。

### 7.3 各能力实现约束

- **Create（创建）**
  - 校验必填项、格式、长度与唯一性；不通过时抛 `BusOperationException` 并给出具体中文字段提示。
  - 使用 `IdGenerateExtension.NewSequentialGuid()` 生成主键；设置 `CreatedBy` / `CreatedName` / `CreatedTime = DateTime.Now`（示例项目可用固定操作人，但字段必须赋值）。
  - 插入后校验影响行数，失败抛业务异常；成功返回 `true`。
  - 记录写操作日志（包含关键业务标识）。
- **Edit（修改）**
  - 校验 `Id` 非空；按 `Id` 查询记录，不存在抛业务异常。
  - 校验可修改字段及唯一性（排除自身 `Id`）；禁止修改不可变字段。
  - 显式更新允许修改的字段，并写入 `ModifiedBy` / `ModifiedName` / `ModifiedTime = DateTime.Now`。
  - 更新失败（影响行数为 0）抛业务异常；成功返回 `true`。
- **Delete（删除）**
  - 校验 `Id` 非空；先查询记录，不存在抛业务异常；命中内置/系统保护标记时抛业务异常。
  - 默认物理删除；需级联清理关联数据时在说明中明确。
  - 删除失败抛业务异常；成功返回 `true`。
  - 页面删除只允许 `POST`，禁止使用 `GET` 删除。
- **Page（分页查询）**
  - 入参继承 `BasePaging`，默认 `PageIndex = 1`、`PageSize = 10`；异常分页参数归一化处理。
  - 使用 `WhereIF` 处理动态条件，`Select` 投影为 `XxxResponse`，默认按 `CreatedTime` 倒序。
  - 使用 `RefAsync<int> total` + `ToPageListAsync(...)`，返回 `new Page<XxxResponse>(request.PageIndex, request.PageSize, data, total)`。
  - 页面查询将分页结果包装为 `PaginationViewModel<XxxResponse>` 或包含 `Page` 属性的页面 ViewModel。
- **Detail（查询单个）**
  - 校验 `Id` 非空；按 `Id` 查询，不存在抛业务异常。
  - 投影为 `XxxResponse` 返回，不返回整实体；敏感字段不得返回。
- **通用接口约束**
  - API 方法统一 `Async` 后缀；页面控制器方法按动作命名（`Index` / `Create` / `Edit` / `Detail` / `Delete`）。
  - 写操作日志与异常日志不得输出密码、Token、密钥等敏感值。
  - API 返回结构必须可被统一反序列化为 `ResultMessage<T>`，不要在业务接口中返回裸 `bool` / 裸对象。
  - 所有新增接口必须同时提供对应页面动作与视图（见第 8 节）。

### 7.4 后端标准骨架（示例）

```csharp
// DTO：Infrastructure/Dto/XxxCreateRequest.cs / XxxEditRequest.cs / XxxRequest.cs / XxxResponse.cs

// 开放 API 控制器（JSON）
[Route("[controller]")]
public class XxxController : Controller
{
    [HttpPost("CreateAsync")]
    public async Task<ResultMessage<bool>> CreateAsync([FromBody] XxxCreateRequest request) { ... }

    [HttpPost("EditAsync")]
    public async Task<ResultMessage<bool>> EditAsync([FromBody] XxxEditRequest request) { ... }

    [HttpPost("DeleteAsync")]
    public async Task<ResultMessage<bool>> DeleteAsync([FromBody] XxxDeleteRequest request) { ... }

    [HttpGet("GetPageAsync")]
    public async Task<ResultMessage<Page<XxxResponse>>> GetPageAsync([FromQuery] XxxRequest request) { ... }

    [HttpGet("GetDetailAsync")]
    public async Task<ResultMessage<XxxResponse>> GetDetailAsync([FromQuery] string id) { ... }
}
```

```csharp
// 页面控制器（MVC）：与开放 API 并存或独立
[Route("[controller]")]
public class XxxPageController : Controller
{
    [HttpGet("Index")]   public async Task<IActionResult> Index(XxxRequest request) { ... }
    [HttpGet("Create")]  public IActionResult Create() { ... }
    [HttpPost("Create")] public async Task<IActionResult> Create([FromForm] XxxCreateRequest request) { ... }
    [HttpGet("Edit")]    public async Task<IActionResult> Edit(string id) { ... }
    [HttpPost("Edit")]   public async Task<IActionResult> Edit([FromForm] XxxEditRequest request) { ... }
    [HttpGet("Detail")]  public async Task<IActionResult> Detail(string id) { ... }
    [HttpPost("Delete")] public async Task<IActionResult> Delete(string id) { ... }
}
```

> 说明：若同一控制器同时承担页面与 API，必须保证动作路由不冲突；优先保持“页面控制器返回 View/Redirect，开放 API 返回 `ResultMessage<T>`”的清晰边界。

## 8. 前端页面约束（Razor MVC）

### 8.1 每个后端服务必须生成的页面

后端每新增一个业务服务的五个能力，前端必须同步生成以下标准页面，缺一不可：

| 后端能力 | 页面文件 | 说明 |
| --- | --- | --- |
| 分页查询 | `Views/{Controller}/Index.cshtml` | 分页列表 + 查询 + 操作入口 |
| 创建 | `Views/{Controller}/Create.cshtml` | 新增表单 |
| 修改 | `Views/{Controller}/Edit.cshtml` | 编辑表单（含隐藏 `Id`） |
| 查询单个 | `Views/{Controller}/Detail.cshtml` | 只读详情 |
| 删除 | 不单独建页 | 在 `Index`（及按需 `Detail`）使用确认弹窗 + `POST Delete` |

- 新增页面后必须在 `Views/Shared/_Layout.cshtml` 菜单中增加入口链接。
- 页面文件必须放在与控制器同名的 `Views/{Controller}/` 目录下。
- 禁止只实现后端接口而不实现页面；页面字段必须与 DTO 字段保持一一对应。

### 8.2 各页面标准结构

**Index.cshtml（分页列表）**

- 顶部提供「新增」按钮，链接到 `Create`；显示 `TempData["Success"]` / `TempData["Error"]` 提示。
- 提供 `GET` 查询表单：输入项 `name` 与 `XxxRequest` 查询字段一致，回显 `Context.Request.Query["字段名"]`；提供搜索与重置按钮。
- 表格展示关键字段与创建时间；操作列固定包含：查看（`Detail?id=`）、编辑（`Edit?id=`）、删除（确认弹窗后 `POST Delete`，隐藏 `id`）。
- 无数据时展示空状态提示与「创建第一条记录」入口。
- 列表底部必须引入分页局部视图：`@await Html.PartialAsync("_Pagination", Model.Page)`。
- `@model` 使用页面 ViewModel（包含 `PaginationViewModel<XxxResponse> Page`）或直接使用分页模型，具体以现有页面风格为准。

**Create.cshtml（创建）**

- 表单 `method="post" action="Create"`；每个字段 `name` 必须与 `XxxCreateRequest` 属性同名。
- 必填字段提供必填提示；展示服务端错误（`ViewData["Error"]` 或 `TempData["Error"]`）。
- 提供重置与保存按钮（使用现有按钮样式，如 `btn-reset`、`btn-save`）；提供返回列表按钮。
- 在 `@section Scripts` 中引入 `_ValidationScriptsPartial`。

**Edit.cshtml（修改）**

- 表单 `method="post" action="Edit"`，必须包含 `<input type="hidden" name="Id" value="@Model.Id" />`。
- 表单字段使用记录当前值回显；不可修改的字段设为 `disabled` 并提供隐藏域或明确说明。
- 提供返回列表、查看（可选）与保存按钮；展示服务端校验错误。
- 字段名必须与 `XxxEditRequest` 属性同名。

**Detail.cshtml（详情）**

- 使用 `<dl class="row">` 只读展示全部业务字段与审计字段；空值安全渲染。
- 提供返回列表按钮；非保护记录提供编辑入口。
- 不放置可编辑表单控件。

### 8.3 交互与样式约束

- 沿用项目现有前端体系（Razor + Bootstrap 5 + Bootstrap Icons + jQuery）；不引入 React/Vue 或其他 UI 框架，除非需求明确。
- 使用现有样式类（如 `card`、`table table-hover`、`btn-add`、`btn-search`、`btn-reset`、`btn-save`、`btn-back`、`btn-view`、`btn-edit`、`btn-delete`、`btn-table-action` 等）；新增样式类前先确认 `wwwroot/css/site.css`，不随意造类名。
- 所有用户可见文案使用中文；日期时间统一格式化展示，避免直接输出难读的原始值。
- 删除必须二次确认（Bootstrap Modal 或 `confirm`），确认后通过 `POST` 提交到 `Delete`。
- 页面脚本放在 `@section Scripts` 中；公共脚本与布局已加载的 jQuery / Bootstrap 不重复引入。
- 视图中不得直接访问数据库、拼 SQL 或写业务判断；只渲染控制器传入的模型。
- 分页、查询、跳转使用现有 `_Pagination` 局部视图与 `BasePaging` 参数（`pageIndex`、`pageSize`），不另起分页参数名。
- 页面必须处理空集合、空字符串、空日期等边界情况，不因空值抛异常。

## 9. 新增业务模块的标准步骤

1. 在 `Infrastructure/Models` 新增实体并定义 SqlSugar 特性与审计字段。
2. 在初始化逻辑的 `InitTables` 中登记实体，按需补充 `EnsureIndex`。
3. 在 `Infrastructure/Dto` 定义 `XxxCreateRequest`、`XxxEditRequest`、`XxxRequest`（继承 `BasePaging`）、`XxxResponse`、`XxxDeleteRequest`。
4. 实现开放 API 五个动作：`CreateAsync`、`EditAsync`、`DeleteAsync`、`GetPageAsync`、`GetDetailAsync`。
5. 实现页面控制器五个动作：`Index`、`Create`（GET/POST）、`Edit`（GET/POST）、`Detail`、`Delete`（POST）。
6. 生成 `Views/{Controller}/Index|Create|Edit|Detail.cshtml` 四个页面，并接入 `_Pagination`、`_ValidationScriptsPartial` 与 `_Layout` 菜单。
7. 按第 10 节执行构建验证，按第 12 节逐项自查。

## 10. 构建与验证命令（通用模板）

```bash
# 1. 还原与构建（替换为实际解决方案文件名）
dotnet restore <Solution>.sln
dotnet build <Solution>.sln

# 2. 运行入口项目（替换为实际可运行项目路径）
dotnet run --project samples/Samples.<Product>

# 3. 测试（仅当仓库实际存在测试工程时执行，否则删除此命令）
dotnet test <Solution>.sln

# 4. 代码检查/格式化（仅当仓库实际配置了对应工具时执行）
# dotnet format <Solution>.sln

# 5. 容器化（仅当仓库提供 docker-compose 时执行；<service> 为实际服务名）
docker compose up -d
docker compose logs -f <service>
docker compose down
```

- 命令中的 `<Solution>`、`<Product>`、`<service>` 均为占位符，执行前先确认项目实际命名与目录。
- 以仓库实际存在的命令为准：没有测试工程或检查工具时不要编造命令，也不要新增未约定的工具链。
- 只改文档或页面时也要确认无编译错误；涉及接口、实体、DTO、视图模型变更时必须执行构建。
- 涉及运行时验证时，说明所需外部依赖（数据库、缓存、消息队列等）与验证步骤。

## 11. 当前仓库已知约束（示例，新项目替换本节）

- 实际运行入口是 `samples/Samples.DotNetCore.EventBus`（`net8.0`）；`.vscode/launch.json`、`.vscode/tasks.json` 中仍指向 `src/Fast.EventBus.Api`、`net6.0`，属于过时配置，不要照抄。
- 保留历史命名空间：`GroupConsumerManager.cs`、`GroupConsumerReconcileService.cs` 使用 `GroupOrder.EventBus.Worker.Host`；`Enums/EventStatusEnums.cs` 使用 `DotNetCore.EventBus.Infrastructure.Models.Enums`。未明确要求时不要改命名空间。
- `Nullable` 在不同工程配置不同（核心工程开启、Infrastructure 与示例工程关闭）；改动前先看所在 `.csproj`。
- `GlobalExceptionFilter` 当前未在 `samples/.../Program.cs` 中注册；如果新增代码依赖它统一处理业务异常，必须先注册或改为显式返回错误，不要假定已生效。
- 示例项目 `appsettings.Development.json` 可能包含真实连接串或密码；任何输出与提交都不得复制，使用占位符。
- `Kafka` 队列已实现（生产者写 Topic、消费者按分组独立消费组 + 手动提交 offset）；`Dashboard` 仍为占位工程，在需求明确前不要在其上扩展功能。
- 多实例并发路径必须保持原子性（例如条件更新认领、确认后删除等），新增类似逻辑不得退化为“先查后改”。

## 12. 完成后检查清单

- [ ] 新增业务服务具备：创建、修改、删除、分页查询、查询单个五个后端能力。
- [ ] 已定义 `CreateRequest`、`EditRequest`、`Request`、`Response` 等 DTO，且字段有中文注释。
- [ ] 开放 API 全部返回 `ResultMessage<T>`，分页返回 `Page<T>`，单个查询返回 `XxxResponse`。
- [ ] 创建/修改/删除有必填校验、存在性校验、查重校验与明确中文错误信息。
- [ ] 实体未直接作为接口入参或返回值；Response 未暴露敏感字段。
- [ ] 表结构变更已同步初始化逻辑与索引。
- [ ] 已生成 `Index`、`Create`、`Edit`、`Detail` 页面，并接入菜单与分页局部视图。
- [ ] 删除操作通过 `POST` + 二次确认完成，未使用 `GET` 删除。
- [ ] 页面字段与 DTO 字段一致，表单 `name` 与属性名一致。
- [ ] 未新增无关依赖、未改动无关文件、未引入真实密钥。
- [ ] `dotnet build` 通过且无新增警告；涉及运行时行为已说明验证步骤。

## 13. 参考文档

- `README.md`：项目构建、运行与环境依赖说明。
- 现有控制器与视图：作为 DTO、接口、页面结构与样式类的实现参照。
