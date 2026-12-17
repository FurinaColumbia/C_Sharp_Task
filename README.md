# 校园报修管理系统（CampusRepair）

CampusRepair 是一个三人 C# 课程项目，用于在 Windows 上登记、跟进和统计校园报修。客户端使用 .NET 10、WPF UI、CommunityToolkit.Mvvm 和 SQLite / EF Core，数据保存在本机。

## 功能

| 页面 | 可以做什么 |
| --- | --- |
| 首页 | 查看报修总量、各状态数量、状态分布、故障分类柱形图和最近待处理报修 |
| 报修登记 | 填写报修人、联系电话、地点、故障分类、描述和优先级。提交后自动生成报修编号 |
| 报修管理 | 按编号、报修人、地点或描述搜索，与分类、状态筛选组合使用。支持排序、查看详情、编辑、删除和导出当前结果 |
| 报修详情 | 按「待处理 → 处理中 → 已完成」更新状态，可加备注并查看流转历史 |
| 设置 | 切换浅色、深色或跟随系统，查看和复制数据库路径，按需生成 12 条虚构演示记录 |

## 使用 Windows 发布包

已验证的发布包为 `CampusRepair-win-x64-890c332.zip`，保存在交付机器的本地 `artifacts/` 目录。拿到 ZIP 后，将其完整解压到 Windows x64 上任意可写目录，再双击解压目录中的 `CampusRepair.exe`。应用与依赖放在一起即可运行，包内自带 .NET 和 WPF 运行时。

首次启动会在 `%LOCALAPPDATA%\CampusRepair\campus_repair.db` 创建数据库，并初始化水电、家具门窗、灯具电路、电子设备、其他五个故障分类。报修列表初始为空。需要展示流程时，可在「设置」中生成演示数据。后续启动继续读取该 Windows 用户的数据。

从源码构建发布包，可按[发布与验收步骤](docs/DEVELOPMENT.md#发布与验收)操作。

## 从源码构建、测试和运行

使用 Windows 和 .NET 10 SDK。若使用 Visual Studio，请安装「.NET 桌面开发」工作负载。首次还原需要访问 NuGet 或使用已配置的可用包源。以下命令从仓库根目录运行。

```powershell
dotnet restore CampusRepair.sln
dotnet build CampusRepair.sln --configuration Release --no-restore
dotnet test CampusRepair.sln --configuration Release --no-build
dotnet run --project src/CampusRepair/CampusRepair.csproj --configuration Release --no-build
```

也可以打开 `CampusRepair.sln`，将 CampusRepair 设为启动项目。发布版验收时构建为 0 错误、0 警告，25 项自动化测试通过。Windows 实机验收结果见[开发文档](docs/DEVELOPMENT.md#验证记录)。

## 项目文档

- `src/CampusRepair/` 是 WPF 客户端和本地业务服务。
- `tests/CampusRepair.Tests/` 是 xUnit 测试项目。
- [开发文档](docs/DEVELOPMENT.md)包含架构、数据与接口约定、发布步骤及问题处理记录。
- [任务树](TASK_TREE.md)记录协作进度。开发前同步远程 `main`，认领并推送后开始工作，完成后记录验证结果。
