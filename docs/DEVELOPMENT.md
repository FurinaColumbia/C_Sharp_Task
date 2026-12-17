# 开发文档（起始约定）

## 工程边界

Views / ViewModels → Services → Data → SQLite；Models 为各层共享。页面和 ViewModel 通过构造函数依赖注入，在 App.xaml.cs 注册；导航由 MainWindow 的 WPF UI NavigationView 配合 DI 完成。现阶段页面均为占位。

## 数据与接口

- Models 包含 RepairOrder、RepairCategory、RepairStatusHistory、AppSettings 及三个枚举。
- 数据库负责人补充 RepairDbContext、数据库初始化和必要分类；使用 Models 中的四张表。RepairOrder.CategoryId 指向分类；RepairStatusHistory.RepairOrderId 指向报修单。删除报修单时删除其历史，已被报修单引用的分类不应删除。编号和分类名唯一，设置仅使用 Id = 1。
- 数据库路径由 Data/DatabasePaths.cs 提供，初始化时创建目录。避免长期共享 DbContext；建议使用 IDbContextFactory<RepairDbContext>，每次操作创建并释放上下文。
- Services/Contracts 中 IRepairOrderService 约定 CRUD、分类、查询、状态变更和历史；IStatisticsService 约定各状态和分类统计。具体实现由相应任务负责人开发并注册。
- SearchAsync：关键词按编号、报修人、地点、描述匹配，可与分类、状态组合筛选；结果含分类，以指定方式排序。GetByIdAsync 未找到返回 null。创建、编辑、删除和状态变更遇到非法输入、非法流转或不存在的记录应明确报告失败。
- 新记录为 Pending；仅允许 Pending → InProgress → Completed；创建及有效状态变更写入历史，并与订单修改在同一次保存中提交。编号由服务生成且不可重复，更新时间和完成时间由服务维护。时间以 UTC 存储，显示时转本地。
- RepairOrderInput 仅包含用户可编辑字段，界面不直接操作数据库。所有页面用自己的 ViewModel，实现时按需注入业务服务；收到数据库变更后重新加载页面统计及列表。
- 页面共同使用 App.xaml 的 WPF UI 主题和全局样式，界面中文，代码命名英文。

上述约定是协作基线，不代表业务已实现；最终开发文档仍需按实际代码补全。
