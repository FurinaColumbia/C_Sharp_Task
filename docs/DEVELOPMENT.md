# 开发文档

## 工程边界

Views / ViewModels → Services → Data → SQLite；Models 为各层共享。页面和 ViewModel 通过构造函数依赖注入，在 App.xaml.cs 注册；导航由 MainWindow 的 WPF UI NavigationView 配合 DI 完成。后端已提供真实服务，页面仍为占位，前端应通过服务接口访问数据。

## 数据库

- 本地 SQLite 文件：`%LOCALAPPDATA%\CampusRepair\campus_repair.db`；使用 EF Core，首次启动由 DatabaseInitializer 自动创建，不删除已有数据库。当前使用 EnsureCreated 初始建表（尚无数据库升级迁移，如未来调整已发布结构需引入迁移，不能删库重建）。
- 四张表：RepairOrders、RepairCategories、RepairStatusHistories、AppSettings。订单 FK 指向分类，删除订单级联删除其历史，已被报修单引用的分类不可删除。编号、分类名称唯一；状态、优先级及设置受数据库检查约束；更新时间和状态作为并发控制字段。
- 初始分类（稳定 ID 1～5）：水电、家具门窗、灯具电路、电子设备、其他。初始设置为 System 主题、Id = 1；首次启动不插入报修单。
- 数据库存储 UTC 时间，读回已恢复 DateTimeKind.Utc。界面显示使用 ToLocalTime()。新订单自动生成编号 BX + 日期 + 随机后缀，与唯一索引配合。
- 独立操作通过 IDbContextFactory<RepairDbContext> 获取并释放上下文；后端服务无共享长生命周期 DbContext。测试使用独立临时磁盘文件，不污染实际数据库。

## 前端调用接口（依赖注入）

以下接口均位于 `CampusRepair.Services.Contracts`，已在 App.xaml.cs 调用 AddCampusRepairBackend() 注册。保留现有方法签名。

| 接口 | 方法 | 说明 |
| --- | --- | --- |
| IRepairOrderService | GetCategoriesAsync() | 返回五种分类，供下拉框绑定 |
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

```powershell
dotnet restore CampusRepair.sln
dotnet build CampusRepair.sln
dotnet test CampusRepair.sln
```

测试覆盖真实 SQLite 建表及固定分类、报修 CRUD、输入校验、状态历史、组合查询排序、统计、数据和设置重开持久化、数据库约束、演示数据及 CSV。WPF 实机展示和端到端操作由前端完成后验证。
