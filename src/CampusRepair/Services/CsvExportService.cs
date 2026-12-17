using System.Globalization;
using System.IO;
using System.Text;
using CampusRepair.Models.Enums;
using CampusRepair.Services.Contracts;

namespace CampusRepair.Services;

public sealed class CsvExportService(IRepairOrderService repairOrders) : ICsvExportService
{
    public async Task<int> ExportAsync(RepairQuery query, Stream destination, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destination);
        if (!destination.CanWrite)
            throw new ArgumentException("导出目标必须可写。", nameof(destination));

        var orders = await repairOrders.SearchAsync(query, cancellationToken);
        // UTF-8 BOM 便于 Windows Excel 正确识别中文，CRLF 兼容常见 CSV 工具。
        await using var writer = new StreamWriter(destination, new UTF8Encoding(true), 4096, leaveOpen: true)
        {
            NewLine = "\r\n"
        };
        await writer.WriteLineAsync("报修编号,报修人,联系电话,报修地点,故障分类,问题描述,优先级,处理状态,登记时间,更新时间,完成时间".AsMemory(),
            cancellationToken);

        foreach (var order in orders)
        {
            string[] cells =
            [
                order.Number, order.ReporterName, order.Phone, order.Location,
                order.Category?.Name ?? "", order.Description,
                PriorityText(order.Priority), StatusText(order.Status),
                FormatLocalTime(order.CreatedAtUtc), FormatLocalTime(order.UpdatedAtUtc),
                order.CompletedAtUtc.HasValue ? FormatLocalTime(order.CompletedAtUtc.Value) : ""
            ];
            string row = string.Join(",", cells.Select(EscapeCell));
            await writer.WriteLineAsync(row.AsMemory(), cancellationToken);
        }
        await writer.FlushAsync(cancellationToken);
        return orders.Count;
    }

    private static string EscapeCell(string cell)
    {
        // 避免用户输入在电子表格中被当作公式执行；所有单元格均按 CSV 规则引用。
        string trimmed = cell.TrimStart();
        if ((trimmed.Length > 0 && trimmed[0] is '=' or '+' or '-' or '@') ||
            (cell.Length > 0 && cell[0] is '\t' or '\r' or '\n'))
            cell = "'" + cell;
        return "\"" + cell.Replace("\"", "\"\"") + "\"";
    }

    private static string FormatLocalTime(DateTime utc) =>
        utc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static string PriorityText(RepairPriority priority) => priority switch
    {
        RepairPriority.High => "高",
        RepairPriority.Medium => "中",
        _ => "普通"
    };

    private static string StatusText(RepairStatus status) => status switch
    {
        RepairStatus.Pending => "待处理",
        RepairStatus.InProgress => "处理中",
        RepairStatus.Completed => "已完成",
        _ => throw new InvalidOperationException("报修状态无效。")
    };
}
