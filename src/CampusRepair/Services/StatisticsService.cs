using CampusRepair.Data;
using CampusRepair.Models.Enums;
using CampusRepair.Services.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CampusRepair.Services;

public sealed class StatisticsService(IDbContextFactory<RepairDbContext> factory) : IStatisticsService
{
    public async Task<RepairStatistics> GetStatisticsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        // 一条 SQL 获取所有分类的各状态数量，包含零条报修的分类。
        // 状态合计与分类合计基于同一查询快照，避免统计数字不一致。
        var rows = await db.RepairCategories.AsNoTracking().OrderBy(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Name,
                Pending = x.Orders.Count(o => o.Status == RepairStatus.Pending),
                InProgress = x.Orders.Count(o => o.Status == RepairStatus.InProgress),
                Completed = x.Orders.Count(o => o.Status == RepairStatus.Completed)
            }).ToListAsync(cancellationToken);

        return new RepairStatistics(
            rows.Sum(x => x.Pending),
            rows.Sum(x => x.InProgress),
            rows.Sum(x => x.Completed),
            rows.Select(x => new CategoryCount(x.Id, x.Name, x.Pending + x.InProgress + x.Completed)).ToList());
    }
}
