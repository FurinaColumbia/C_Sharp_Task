using System.Globalization;
using System.Text.RegularExpressions;
using CampusRepair.Data;
using CampusRepair.Models;
using CampusRepair.Models.Enums;
using CampusRepair.Services.Contracts;
using Microsoft.EntityFrameworkCore;

namespace CampusRepair.Services;

public sealed class RepairOrderService(IDbContextFactory<RepairDbContext> factory) : IRepairOrderService
{
    public async Task<IReadOnlyList<RepairOrder>> SearchAsync(
        RepairQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!Enum.IsDefined(query.Sort))
            throw new ArgumentException("排序方式无效。", nameof(query));
        if (query.Status.HasValue && !Enum.IsDefined(query.Status.Value))
            throw new ArgumentException("报修状态无效。", nameof(query));
        if (query.CategoryId is <= 0)
            throw new ArgumentException("故障分类无效。", nameof(query));

        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        IQueryable<RepairOrder> orders = db.RepairOrders.AsNoTracking().Include(x => x.Category);
        string? keyword = query.Keyword?.Trim().ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            orders = orders.Where(x => x.Number.ToLower().Contains(keyword)
                || x.ReporterName.ToLower().Contains(keyword)
                || x.Location.ToLower().Contains(keyword)
                || x.Description.ToLower().Contains(keyword));
        }
        if (query.CategoryId is int categoryId)
            orders = orders.Where(x => x.CategoryId == categoryId);
        if (query.Status is RepairStatus status)
            orders = orders.Where(x => x.Status == status);

        orders = query.Sort switch
        {
            RepairSort.CreatedOldest => orders.OrderBy(x => x.CreatedAtUtc).ThenBy(x => x.Id),
            RepairSort.PriorityHighest => orders.OrderByDescending(x => x.Priority)
                .ThenByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id),
            RepairSort.Status => orders.OrderBy(x => x.Status)
                .ThenByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id),
            _ => orders.OrderByDescending(x => x.CreatedAtUtc).ThenByDescending(x => x.Id)
        };
        return await orders.ToListAsync(cancellationToken);
    }

    public async Task<RepairOrder?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.RepairOrders.AsNoTracking().Include(x => x.Category)
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<RepairCategory>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        return await db.RepairCategories.AsNoTracking().OrderBy(x => x.Id).ToListAsync(cancellationToken);
    }

    public async Task<RepairOrder> CreateAsync(RepairOrderInput input, CancellationToken cancellationToken = default)
    {
        input = Validate(input);
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var category = await RequireCategoryAsync(db, input.CategoryId, cancellationToken);
        DateTime now = DateTime.UtcNow;
        // 日期便于人工识别；随机后缀 + 数据库唯一索引避免编号重复。
        string suffix = Guid.NewGuid().ToString("N")[..16].ToUpperInvariant();
        var order = new RepairOrder
        {
            Number = $"BX{now.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}-{suffix}",
            Status = RepairStatus.Pending,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        ApplyInput(order, input, category);
        order.StatusHistories.Add(new RepairStatusHistory
        {
            FromStatus = null,
            ToStatus = RepairStatus.Pending,
            ChangedAtUtc = now,
            Remark = "登记报修"
        });
        db.RepairOrders.Add(order);
        await db.SaveChangesAsync(cancellationToken); // 订单和首次历史同一事务保存。
        return order;
    }

    public async Task<RepairOrder> UpdateAsync(int id, RepairOrderInput input, CancellationToken cancellationToken = default)
    {
        input = Validate(input);
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var order = await RequireOrderAsync(db, id, cancellationToken);
        var category = await RequireCategoryAsync(db, input.CategoryId, cancellationToken);
        ApplyInput(order, input, category);
        order.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return order;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var order = await RequireOrderAsync(db, id, cancellationToken);
        db.RepairOrders.Remove(order);
        // 数据库外键级联删除状态历史，不留下孤立记录。
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<RepairOrder> ChangeStatusAsync(int id, RepairStatus newStatus, string? remark = null,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(newStatus))
            throw new ArgumentException("报修状态无效。", nameof(newStatus));
        remark = string.IsNullOrWhiteSpace(remark) ? null : remark.Trim();
        if (remark?.Length > 500)
            throw new ArgumentException("处理备注不能超过 500 个字符。", nameof(remark));

        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        var order = await RequireOrderAsync(db, id, cancellationToken);
        RepairStatus oldStatus = order.Status;
        bool allowed = (oldStatus, newStatus) is
            (RepairStatus.Pending, RepairStatus.InProgress) or
            (RepairStatus.InProgress, RepairStatus.Completed);
        if (!allowed)
            throw new InvalidOperationException("只能按待处理 → 处理中 → 已完成的顺序更新状态。");

        DateTime now = DateTime.UtcNow;
        order.Status = newStatus;
        order.UpdatedAtUtc = now;
        order.CompletedAtUtc = newStatus == RepairStatus.Completed ? now : null;
        db.RepairStatusHistories.Add(new RepairStatusHistory
        {
            RepairOrderId = order.Id,
            FromStatus = oldStatus,
            ToStatus = newStatus,
            ChangedAtUtc = now,
            Remark = remark
        });
        await db.SaveChangesAsync(cancellationToken);
        return order;
    }

    public async Task<IReadOnlyList<RepairStatusHistory>> GetHistoryAsync(
        int id, CancellationToken cancellationToken = default)
    {
        await using var db = await factory.CreateDbContextAsync(cancellationToken);
        if (!await db.RepairOrders.AnyAsync(x => x.Id == id, cancellationToken))
            throw new KeyNotFoundException("报修单不存在或已删除。");
        return await db.RepairStatusHistories.AsNoTracking().Where(x => x.RepairOrderId == id)
            .OrderBy(x => x.ChangedAtUtc).ThenBy(x => x.Id).ToListAsync(cancellationToken);
    }

    private static async Task<RepairOrder> RequireOrderAsync(RepairDbContext db, int id, CancellationToken token) =>
        await db.RepairOrders.Include(x => x.Category).SingleOrDefaultAsync(x => x.Id == id, token)
        ?? throw new KeyNotFoundException("报修单不存在或已删除。");

    private static async Task<RepairCategory> RequireCategoryAsync(RepairDbContext db, int id, CancellationToken token) =>
        await db.RepairCategories.SingleOrDefaultAsync(x => x.Id == id, token)
        ?? throw new ArgumentException("所选故障分类不存在。", nameof(id));

    private static void ApplyInput(RepairOrder order, RepairOrderInput input, RepairCategory category)
    {
        order.ReporterName = input.ReporterName;
        order.Phone = input.Phone;
        order.Location = input.Location;
        order.CategoryId = category.Id;
        order.Category = category;
        order.Description = input.Description;
        order.Priority = input.Priority;
    }

    private static RepairOrderInput Validate(RepairOrderInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        string reporter = Required(input.ReporterName, 50, "报修人");
        string phone = Required(input.Phone, 30, "联系电话");
        string location = Required(input.Location, 200, "报修地点");
        string description = Required(input.Description, 2000, "问题描述");

        // 接受 7~15 位数字及常见区号/国际号码分隔符，不限定某个中国运营商号段。
        int digits = phone.Count(c => c is >= '0' and <= '9');
        if (digits is < 7 or > 15 || !Regex.IsMatch(phone, @"^\+?[0-9][0-9 ()-]*[0-9]$"))
            throw new ArgumentException("联系电话格式不正确：请输入 7~15 位数字，可包含常见分隔符。", nameof(input));
        if (input.CategoryId <= 0)
            throw new ArgumentException("请选择故障分类。", nameof(input));
        if (!Enum.IsDefined(input.Priority))
            throw new ArgumentException("优先级无效。", nameof(input));

        return input with { ReporterName = reporter, Phone = phone, Location = location, Description = description };
    }

    private static string Required(string? value, int max, string label)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{label}不能为空。");
        string trimmed = value.Trim();
        if (trimmed.Length > max)
            throw new ArgumentException($"{label}不能超过 {max} 个字符。");
        return trimmed;
    }
}
