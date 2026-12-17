using CampusRepair.Models.Enums;

namespace CampusRepair.Services.Contracts;

public enum RepairSort
{
    CreatedNewest,
    CreatedOldest,
    PriorityHighest,
    Status
}

public sealed record RepairQuery(
    string? Keyword = null,
    int? CategoryId = null,
    RepairStatus? Status = null,
    RepairSort Sort = RepairSort.CreatedNewest
);
