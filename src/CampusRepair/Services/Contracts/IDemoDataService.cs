namespace CampusRepair.Services.Contracts;

public interface IDemoDataService
{
    /// <summary>非破坏性地补充缺失的虚构演示记录，返回新增数量。</summary>
    Task<int> GenerateAsync(CancellationToken cancellationToken = default);
}
