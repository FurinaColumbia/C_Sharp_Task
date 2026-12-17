using CampusRepair.Models.Enums;

namespace CampusRepair.Services.Contracts;

// 创建和编辑只接收用户可修改的业务字段；编号、状态和时间由服务维护。
public sealed record RepairOrderInput(
    string ReporterName,
    string Phone,
    string Location,
    int CategoryId,
    string Description,
    RepairPriority Priority = RepairPriority.Normal
);
