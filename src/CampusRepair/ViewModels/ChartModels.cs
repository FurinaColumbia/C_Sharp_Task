using CampusRepair.Presentation;

namespace CampusRepair.ViewModels;

/// <summary>状态分布的一段，Ratio 为占总报修数的比例。</summary>
public sealed record StatusSegment(string Label, int Count, double Ratio, string BrushKey);

/// <summary>故障分类的一条横向柱形。</summary>
public sealed record CategoryBarItem(string Label, int Count, double Ratio, string BrushKey);

/// <summary>把比例转换为星号列宽，使图表随窗口宽度自适应而不溢出。</summary>
public static class ChartMath
{
    public static double Ratio(int value, int total) =>
        total <= 0 || value <= 0 ? 0d : (double)value / total;

    /// <summary>按最大分类数量归一化，保证最长柱形占满可用宽度。</summary>
    public static double Normalized(int value, int max) =>
        max <= 0 || value <= 0 ? 0d : (double)value / max;

    public static IReadOnlyList<StatusSegment> BuildStatusSegments(int pending, int inProgress, int completed)
    {
        int total = pending + inProgress + completed;
        return
        [
            new StatusSegment(DisplayText.Status(Models.Enums.RepairStatus.Pending), pending,
                Ratio(pending, total), "SystemFillColorCautionBrush"),
            new StatusSegment(DisplayText.Status(Models.Enums.RepairStatus.InProgress), inProgress,
                Ratio(inProgress, total), "SystemAccentColorPrimaryBrush"),
            new StatusSegment(DisplayText.Status(Models.Enums.RepairStatus.Completed), completed,
                Ratio(completed, total), "SystemFillColorSuccessBrush")
        ];
    }
}
