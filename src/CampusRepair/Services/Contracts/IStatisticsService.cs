namespace CampusRepair.Services.Contracts;

public sealed record CategoryCount(int CategoryId, string CategoryName, int Count);

public sealed record RepairStatistics(
    int Pending,
    int InProgress,
    int Completed,
    IReadOnlyList<CategoryCount> Categories)
{
    public int Total => Pending + InProgress + Completed;
}

public interface IStatisticsService
{
    Task<RepairStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default);
}
