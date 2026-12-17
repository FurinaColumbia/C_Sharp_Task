using System.IO;

namespace CampusRepair.Services.Contracts;

public interface ICsvExportService
{
    /// <summary>按指定筛选及排序导出 UTF-8 CSV，返回数据行数；不关闭调用者提供的流。</summary>
    Task<int> ExportAsync(RepairQuery query, Stream destination, CancellationToken cancellationToken = default);
}
