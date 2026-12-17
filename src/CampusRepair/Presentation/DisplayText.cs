using CampusRepair.Models.Enums;
using CampusRepair.Services.Contracts;

namespace CampusRepair.Presentation;

/// <summary>界面显示文案。数据库中的枚举值不直接作为显示文本。</summary>
public static class DisplayText
{
    public static string Status(RepairStatus status) => status switch
    {
        RepairStatus.Pending => "待处理",
        RepairStatus.InProgress => "处理中",
        RepairStatus.Completed => "已完成",
        _ => status.ToString()
    };

    public static string Priority(RepairPriority priority) => priority switch
    {
        RepairPriority.Normal => "普通",
        RepairPriority.Medium => "中",
        RepairPriority.High => "高",
        _ => priority.ToString()
    };

    public static string Sort(RepairSort sort) => sort switch
    {
        RepairSort.CreatedNewest => "最新登记",
        RepairSort.CreatedOldest => "最早登记",
        RepairSort.PriorityHighest => "优先级最高",
        RepairSort.Status => "按状态",
        _ => sort.ToString()
    };

    public static string Theme(AppTheme theme) => theme switch
    {
        AppTheme.Light => "浅色",
        AppTheme.Dark => "深色",
        AppTheme.System => "跟随系统",
        _ => theme.ToString()
    };

    /// <summary>状态流转描述，首次登记时没有来源状态。</summary>
    public static string Transition(RepairStatus? from, RepairStatus to) =>
        from is null ? $"登记 → {Status(to)}" : $"{Status(from.Value)} → {Status(to)}";
}
