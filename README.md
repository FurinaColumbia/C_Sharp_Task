# 校园报修管理系统（CampusRepair）

三人 C# 课程项目，使用 .NET 10、WPF UI（Fluent Design）、MVVM 和 SQLite / EF Core。规划功能：报修登记、报修单管理、搜索筛选、统计以及 CSV 导出。

当前为后端版本：SQLite 数据库、报修业务、查询统计、主题设置持久化、CSV 导出及演示数据服务已实现；各业务页面仍待前端接入。

## 开发环境与启动

- Windows 10/11，安装 .NET 10 SDK；使用 Visual Studio 时安装“.NET 桌面开发”工作负载并确认支持 .NET 10。
- 克隆仓库后，在根目录执行以下命令（首次需要联网还原 NuGet 包）：

```powershell
dotnet restore CampusRepair.sln
dotnet build CampusRepair.sln
dotnet test CampusRepair.sln
dotnet run --project src/CampusRepair/CampusRepair.csproj
```

也可以双击 `CampusRepair.sln`，将 CampusRepair 设为启动项目后运行。

## 协作方式

开发前请先同步 main 并阅读 [TASK_TREE.md](TASK_TREE.md)。先认领并成功推送，再开发对应功能；完成后附上基本验证结果并更新任务状态。可以在任务分支开发，合入 main 后再标为完成。

## 目录结构

- `src/CampusRepair/`：WPF 主项目，按 Models、Data、Services、ViewModels、Views 等组织。
- `tests/CampusRepair.Tests/`：xUnit 测试项目。
- `docs/`：开发文档、架构图、演示和答辩材料。
- `AGENTS.md`：AI 协作者的基本规则。

运行时数据库约定为 `%LOCALAPPDATA%\CampusRepair\campus_repair.db`，不会提交至仓库；演示请使用虚构报修数据。

首次启动数据库自动创建并初始化五个故障分类；不默认插入任何报修记录。开发者请参考 [开发文档](docs/DEVELOPMENT.md) 中的服务接口与调用约定。
