using CampusRepair.Data;
using CampusRepair.Models;
using CampusRepair.Models.Enums;
using CampusRepair.Services.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CampusRepair.Services;

public sealed class DemoDataService(IDbContextFactory<RepairDbContext> factory) : IDemoDataService
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    private static readonly (int CategoryId, string Location, string Description)[] Samples =
    [
        (1, "示例宿舍 A-101", "洗手池水龙头漏水"),
        (2, "示例教学楼 B-203", "教室后门合页松动"),
        (3, "示例教学楼 C-302", "讲台旁照明不亮"),
        (4, "示例机房 D-201", "投影设备无法显示"),
        (5, "示例公共区域 E-01", "公共饮水区标识损坏"),
        (1, "示例宿舍 A-205", "淋浴喷头出水异常"),
        (2, "示例图书馆 B-02", "阅览桌椅松动"),
        (3, "示例宿舍 A-303", "走廊灯具闪烁"),
        (4, "示例教学楼 C-405", "多媒体音箱无声音"),
        (5, "示例活动室 E-03", "墙面公示栏破损"),
        (1, "示例食堂 F-01", "洗手区排水不畅"),
        (3, "示例图书馆 B-03", "阅览区部分插座失效")
    ];

    public async Task<int> GenerateAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await using var db = await factory.CreateDbContextAsync(cancellationToken);
            var existing = (await db.RepairOrders.AsNoTracking().Select(x => x.Number)
                .Where(x => x.StartsWith("DEMO-")).ToListAsync(cancellationToken)).ToHashSet();
            var categories = (await db.RepairCategories.AsNoTracking().Select(x => x.Id)
                .ToListAsync(cancellationToken)).ToHashSet();

            DateTime now = DateTime.UtcNow;
            int added = 0;
            for (int i = 0; i < Samples.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string number = $"DEMO-{i + 1:0000}";
                if (existing.Contains(number))
                    continue;

                var sample = Samples[i];
                if (!categories.Contains(sample.CategoryId))
                    throw new InvalidOperationException("演示数据所需的默认故障分类缺失。");

                DateTime created = now.AddDays(-i - 1);
                var order = new RepairOrder
                {
                    Number = number,
                    ReporterName = $"演示报修人 {i + 1:00}",
                    Phone = "00000000000",
                    Location = sample.Location,
                    CategoryId = sample.CategoryId,
                    Description = sample.Description,
                    Priority = (RepairPriority)(i % 3),
                    Status = (RepairStatus)(i / 4),
                    CreatedAtUtc = created,
                    UpdatedAtUtc = created
                };
                order.StatusHistories.Add(new RepairStatusHistory
                {
                    ToStatus = RepairStatus.Pending, ChangedAtUtc = created, Remark = "演示登记"
                });
                if (order.Status is RepairStatus.InProgress or RepairStatus.Completed)
                {
                    order.UpdatedAtUtc = created.AddHours(1);
                    order.StatusHistories.Add(new RepairStatusHistory
                    {
                        FromStatus = RepairStatus.Pending, ToStatus = RepairStatus.InProgress,
                        ChangedAtUtc = order.UpdatedAtUtc, Remark = "演示受理"
                    });
                }
                if (order.Status == RepairStatus.Completed)
                {
                    order.UpdatedAtUtc = created.AddHours(3);
                    order.CompletedAtUtc = order.UpdatedAtUtc;
                    order.StatusHistories.Add(new RepairStatusHistory
                    {
                        FromStatus = RepairStatus.InProgress, ToStatus = RepairStatus.Completed,
                        ChangedAtUtc = order.UpdatedAtUtc, Remark = "演示完成"
                    });
                }
                db.RepairOrders.Add(order);
                added++;
            }
            await db.SaveChangesAsync(cancellationToken);
            return added;
        }
        finally
        {
            _gate.Release();
        }
    }
}
