# CampusRepair 开发文档

## 工程边界

- `Views/` 包含主窗口、首页、报修登记、报修管理、设置和详情／编辑视图。WPF UI 的 `NavigationView` 切换页面，XAML 通过数据绑定和命令调用 `ViewModels/`。
- `Services/` 实现报修业务、统计、设置、CSV 导出和演示数据。ViewModel 依赖 `Services/Contracts/` 中的接口，业务服务通过 `Data/` 的 EF Core 上下文访问 SQLite。`Models/` 定义共享数据类型。
- `Presentation/` 负责主题、导航、窗口与文件对话框、提示和数据变更通知。`App.xaml.cs` 注册依赖、初始化数据库、恢复主题并显示主窗口。
- `RepairDataNotifier` 在报修数据变化后通知页面。页面进入时订阅并查询，离开时解除订阅。登记和编辑复用 `RepairFormViewModel` 和 `RepairFormFields`，保持字段校验与表单行为一致。

## 数据库

- 本地 SQLite 文件：`%LOCALAPPDATA%\CampusRepair\campus_repair.db`；使用 EF Core，首次启动由 DatabaseInitializer 自动创建，不删除已有数据库。当前使用 EnsureCreated 初始建表（尚无数据库升级迁移，如未来调整已发布结构需引入迁移，不能删库重建）。
- 四张表：RepairOrders、RepairCategories、RepairStatusHistories、AppSettings。订单 FK 指向分类，删除订单级联删除其历史，已被报修单引用的分类不可删除。编号、分类名称唯一；状态、优先级及设置受数据库检查约束；更新时间和状态作为并发控制字段。
- 初始分类（稳定 ID 1～5）：水电、家具门窗、灯具电路、电子设备、其他。初始设置为 System 主题、Id = 1；首次启动不插入报修单。
- 数据库存储 UTC 时间，读回已恢复 DateTimeKind.Utc。界面显示使用 ToLocalTime()。新订单自动生成编号 BX + 日期 + 随机后缀，与唯一索引配合。
- 独立操作通过 IDbContextFactory<RepairDbContext> 获取并释放上下文；后端服务无共享长生命周期 DbContext。测试使用独立临时磁盘文件，不污染实际数据库。

## 前端调用接口（依赖注入）

以下接口位于 `CampusRepair.Services.Contracts`，由 `App.xaml.cs` 调用 `AddCampusRepairBackend()` 注册。表中省略了可选的取消令牌参数。

| 接口 | 方法 | 说明 |
| --- | --- | --- |
| IRepairOrderService | GetCategoriesAsync() | 返回数据库中的故障分类，供下拉框绑定 |
| IRepairOrderService | SearchAsync(RepairQuery) | 查询含 Category 的报修单列表 |
| IRepairOrderService | GetByIdAsync(id) | 获取详情（不存在返回 null） |
| IRepairOrderService | CreateAsync(RepairOrderInput) | 新建报修并写入首次状态历史 |
| IRepairOrderService | UpdateAsync(id, RepairOrderInput) | 修改用户字段，不改变编号、创建时间与状态 |
| IRepairOrderService | DeleteAsync(id) | 永久删除报修及关联历史；前端须确认 |
| IRepairOrderService | ChangeStatusAsync(id, newStatus, remark) | 仅允许 Pending → InProgress → Completed |
| IRepairOrderService | GetHistoryAsync(id) | 按时间顺序返回处理历史 |
| IStatisticsService | GetStatisticsAsync() | Total / Pending / InProgress / Completed / Categories，包含零条报修的分类 |
| ISettingsService | GetThemeAsync() / SetThemeAsync(theme) | 持久化 System / Light / Dark；主题的实际应用由前端完成 |
| ISettingsService | DatabaseFilePath | 数据库实际路径，可在设置页显示 |
| ICsvExportService | ExportAsync(query, destination) | 以当前筛选及排序导出 UTF-8 BOM CSV，destination 为调用者打开的可写 Stream，返回行数且不关闭流 |
| IDemoDataService | GenerateAsync() | 补充缺失的 12 条虚构演示记录，返回新增数量；重复执行不会重复插入相同编号，也不清空现有数据 |

```csharp
// 例：报修查询。ViewModel 构造函数注入 IRepairOrderService。
var query = new RepairQuery(Keyword: "宿舍", CategoryId: 1,
    Status: RepairStatus.Pending, Sort: RepairSort.PriorityHighest);
var orders = await repairService.SearchAsync(query);

// 排序：CreatedNewest（默认）、CreatedOldest、PriorityHighest、Status。
// 不限制状态/分类时传 null，不应自行传 0 替代所有分类。
var created = await repairService.CreateAsync(
    new RepairOrderInput("演示报修人", "00000000000", "示例宿舍 A-101", 1, "水龙头漏水"));
await repairService.ChangeStatusAsync(created.Id, RepairStatus.InProgress, "已受理");
var history = await repairService.GetHistoryAsync(created.Id);

// 当前筛选导出：文件对话框由前端实现；调用者负责关闭流。
// await using var output = File.Create(selectedPath);
// int exported = await csvService.ExportAsync(query, output);
```

状态显示：Pending=待处理、InProgress=处理中、Completed=已完成。优先级显示：Normal=普通、Medium=中、High=高。数据库中的枚举值不要当作显示文案。状态历史的 FromStatus 为 null 表示首次登记。

## 校验与交互约定

- 关键词按编号、报修人、地点、描述进行字面模糊匹配（英文不区分大小写），可与状态和分类组合筛选。列表结果已按指定方式排序。
- 创建和编辑时必填：姓名（50 字符以内）、联系电话（30 字符以内、7～15 位数字，允许常见分隔符）、地点（200 字符以内）、有效分类、描述（2000 字符以内）、有效优先级。文本首尾空白自动去除；号码校验为格式校验，不验证号码归属或是否实际可接通。
- 创建时状态固定 Pending；不允许跳过、倒退或重复流转。更新状态与历史在同一次 SaveChanges 中完成；备注可空，最长 500 字符。
- 捕获 ArgumentException（输入无效）、KeyNotFoundException（单据已删除或不存在）、InvalidOperationException（非法状态流转）、DbUpdateConcurrencyException（记录已变化，重新加载）及其他 DbUpdateException/IO 异常，向用户提供明确反馈。不要吞掉失败并假报成功；取消时不报操作成功。
- 页面数据和状态应在进入页面及新增、编辑、删除、状态更新、生成演示数据后重新查询；不要把查询结果当作 EF 已跟踪实体直接修改或保存。页面使用各自 ViewModel、命令与绑定，新增依赖在 App.xaml.cs 注册。
- CSV 使用 UTF-8 BOM、标准引号转义，防止内容被电子表格当作公式。调用者选择文件位置、管理文件流，并在导出成功后显示实际行数；失败时提示，不要覆盖用户未确认的文件。
- 演示数据全部为虚构内容，编号前缀 DEMO-，默认 12 条；不会删除或覆盖用户记录。用户删除某条演示单后再次生成会补回缺失编号。
- UI 统一使用 App.xaml 的 WPF UI 资源、Fluent Design；界面中文、代码命名英文。

## 构建与测试

在 Windows 的仓库根目录运行。项目目标框架为 `net10.0-windows`，GitHub Actions 在 Windows 上运行相同的 Release 构建和测试。

```powershell
dotnet restore CampusRepair.sln
dotnet build CampusRepair.sln --configuration Release --no-restore
dotnet test CampusRepair.sln --configuration Release --no-build
dotnet run --project src/CampusRepair/CampusRepair.csproj --configuration Release --no-build
```

后端测试覆盖 SQLite 建表及固定分类、报修增删改查、输入校验、状态历史、组合查询与排序、统计、重开数据库后的持久化、数据库约束、演示数据和 CSV。ViewModel 测试用临时 SQLite 数据库执行登记、编辑、状态更新、列表筛选、删除确认和导出命令，使用测试替身处理窗口交互。实际窗口、模态浮层和保存对话框通过 Windows 实机验证。

## 发布与验收

当前交付目标是 Windows x64 自包含 ZIP。以下命令从主项目的发布输出打包，文件名以当前 Git 提交号标识。请在仓库根目录运行，首次自包含发布需要还原对应的 Windows x64 运行时包。

```powershell
$revision = git rev-parse --short HEAD
if ($LASTEXITCODE -ne 0) { throw "无法读取 Git 提交号。" }
$publishDir = "artifacts/publish/win-x64-$revision"
$archive = "artifacts/CampusRepair-win-x64-$revision.zip"
if ((Test-Path -LiteralPath $publishDir) -or (Test-Path -LiteralPath $archive)) {
    throw "本次发布的目录或 ZIP 已存在，请先归档已有文件。"
}

dotnet publish src/CampusRepair/CampusRepair.csproj --configuration Release `
    --runtime win-x64 --self-contained true -p:RuntimeFrameworkVersion=10.0.16 `
    -p:DebugType=None -p:DebugSymbols=false --output $publishDir
if ($LASTEXITCODE -ne 0) { throw "发布失败。" }

Compress-Archive -Path "$publishDir/*" -DestinationPath $archive -ErrorAction Stop
Get-FileHash -LiteralPath $archive -Algorithm SHA256
```

交付时保留整个 ZIP。完整解压后直接运行根目录的 `CampusRepair.exe`，同目录的运行时与本机库会被加载。README、开发文档和任务树作为独立的 Markdown 文件保存在仓库。发布 ZIP 放在本地 `artifacts/`。

验收时将 ZIP 解压到源码目录以外，从解压目录启动，确认主窗口与首页显示正常。打开报修管理，确认 SQLite 可以读取数据，再关闭程序。程序运行期间可用以下命令检查模块的加载路径。

```powershell
(Get-Process -Name CampusRepair).Modules |
    Where-Object ModuleName -in 'coreclr.dll', 'hostfxr.dll', 'wpfgfx_cor3.dll', 'e_sqlite3.dll' |
    Select-Object ModuleName, FileName
```

四个模块的路径应指向本次解压目录。数据库路径可在设置页查看，与解压目录独立。调试或验收宜使用虚构数据。

## 验证记录

- Release 构建 0 错误、0 警告，25 项自动化测试通过。
- Windows 界面联调（`ebb6bf0`）验证了详情打开和关闭、编辑取消和保存、两步状态更新及历史刷新、删除取消和确认，以及从 Windows 保存窗口导出筛选后的一条报修。联调临时单据已删除。
- Windows 发布验收（`890c332`）在本机将 ZIP 解压到源码目录外，首页与列表读取了已有的 12 条演示记录，应用正常退出。进程模块路径确认 .NET 10.0.16、WPF 和 SQLite 均来自解压目录。

## 开发过程中遇到的问题

| 问题 | 处理与验证 |
| --- | --- |
| WPF UI 的 `ContentDialog` 承载详情、编辑视图时，内容区和页脚按钮点击后无法关闭弹窗。 | 由主窗口承载 `ModalOverlay`，详情和编辑 ViewModel 发出 `CloseRequested`，宿主根据结果关闭。删除和演示数据等简单确认继续使用 WPF UI 的 `ContentDialog`。实机验证了详情关闭、编辑取消和保存。 |
| 报修列表的「报修人」与「登记时间」列发生截断。 | 将两列分别从 100、140 加宽至 145、180 个 WPF 设备无关像素，保留横向滚动，并在运行中的客户端核对列宽与内容。 |
| 用截图换算点击位置有固定偏移，脚本难以稳定操作表单。 | 改用 Windows UI Automation 查找实际控件并调用其操作模式。系统「另存为」窗口通过其文件名和保存控件完成操作，再检查落盘 CSV 的行数和编号。临时截图与坐标脚本在联调后清理。 |
| 已启动的调试程序占用 `CampusRepair.exe`，构建报文件被锁定。 | 正常关闭正在运行的调试实例，再运行构建和测试。 |
| GitHub HTTPS 连接被重置，自包含发布还原运行时包时长时间停在还原阶段。 | Git 操作用单次命令指定本机可用的 SOCKS5 代理。发布时确认原缓存中的运行时包未下载完整，经可用代理从 NuGet 下载 Windows x64 的 .NET 和 Windows Desktop 10.0.16 运行时包，以临时本地包源完成还原和发布。代理和临时包源仅用于本次操作。 |
