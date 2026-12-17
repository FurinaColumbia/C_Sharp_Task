# CampusRepair 协作约定

- 修改前先同步 main 并阅读 TASK_TREE.md，确认任务仍可认领。更新任务树且推送成功后再开始；不得重复实现已被其他人认领的任务，也不得擅改其负责的文件。
- 完成后至少构建、运行相关测试并记录结果；只有代码已经合入且基本验证通过才标记完成。不能验证时明确注明，不伪造通过结果。不强制推送。
- 技术栈：.NET 10 / WPF UI / CommunityToolkit.Mvvm / SQLite + EF Core / xUnit。保持单 WPF 主项目、单测试项目，避免不必要的抽象。
- XAML 与 ViewModel 分离，业务规则在 Services，数据库访问在 Data，共享数据类型在 Models 和 Services/Contracts。新增页面及服务在 App.xaml.cs 注册；公共接口和数据模型若需变更先与受影响成员协调。
- README 中有构建、测试与运行命令。Windows 上验证 WPF。不得提交编译产物、运行时数据库、真实个人信息或密钥。
