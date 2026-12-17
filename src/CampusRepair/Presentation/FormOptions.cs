using CampusRepair.Models.Enums;
using CampusRepair.Services.Contracts;

namespace CampusRepair.Presentation;

/// <summary>下拉框选项：值与显示文本分离，避免把枚举值直接显示给用户。</summary>
public sealed record EnumOption<T>(T Value, string Text);

/// <summary>分类筛选项，Id 为 null 表示不限分类。</summary>
public sealed record CategoryFilterOption(int? Id, string Text);

public static class FormOptions
{
    public static IReadOnlyList<EnumOption<RepairPriority>> Priorities { get; } =
    [
        new(RepairPriority.Normal, DisplayText.Priority(RepairPriority.Normal)),
        new(RepairPriority.Medium, DisplayText.Priority(RepairPriority.Medium)),
        new(RepairPriority.High, DisplayText.Priority(RepairPriority.High))
    ];

    public static IReadOnlyList<EnumOption<RepairSort>> Sorts { get; } =
    [
        new(RepairSort.CreatedNewest, DisplayText.Sort(RepairSort.CreatedNewest)),
        new(RepairSort.CreatedOldest, DisplayText.Sort(RepairSort.CreatedOldest)),
        new(RepairSort.PriorityHighest, DisplayText.Sort(RepairSort.PriorityHighest)),
        new(RepairSort.Status, DisplayText.Sort(RepairSort.Status))
    ];

    /// <summary>状态筛选项，null 表示全部状态。</summary>
    public static IReadOnlyList<EnumOption<RepairStatus?>> StatusFilters { get; } =
    [
        new(null, "全部状态"),
        new(RepairStatus.Pending, DisplayText.Status(RepairStatus.Pending)),
        new(RepairStatus.InProgress, DisplayText.Status(RepairStatus.InProgress)),
        new(RepairStatus.Completed, DisplayText.Status(RepairStatus.Completed))
    ];

    public static IReadOnlyList<CategoryFilterOption> CategoryFilters { get; } =
        [new CategoryFilterOption(null, "全部分类")];

    public static IReadOnlyList<EnumOption<AppTheme>> Themes { get; } =
    [
        new(AppTheme.Light, DisplayText.Theme(AppTheme.Light)),
        new(AppTheme.Dark, DisplayText.Theme(AppTheme.Dark)),
        new(AppTheme.System, DisplayText.Theme(AppTheme.System))
    ];
}
