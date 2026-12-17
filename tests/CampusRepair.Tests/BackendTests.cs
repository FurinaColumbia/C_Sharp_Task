using System.IO;
using System.Text;
using CampusRepair.Data;
using CampusRepair.Models;
using CampusRepair.Models.Enums;
using CampusRepair.Services;
using CampusRepair.Services.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CampusRepair.Tests;

public sealed class BackendTests
{
    internal sealed class TestDatabase : IDisposable
    {
        private readonly string _directory = Path.Combine(Path.GetTempPath(), "CampusRepairTests", Guid.NewGuid().ToString("N"));
        public string FilePath => Path.Combine(_directory, "repair.db");
        public ServiceProvider Services { get; }

        public TestDatabase()
        {
            Services = Open();
        }

        public ServiceProvider Open()
        {
            var provider = new ServiceCollection().AddCampusRepairBackend(FilePath).BuildServiceProvider();
            try
            {
                provider.GetRequiredService<DatabaseInitializer>().Initialize();
                return provider;
            }
            catch
            {
                provider.Dispose();
                throw;
            }
        }

        public T Get<T>() where T : notnull => Services.GetRequiredService<T>();

        public void Dispose()
        {
            Services.Dispose();
            if (Directory.Exists(_directory))
                Directory.Delete(_directory, recursive: true);
        }
    }

    private static RepairOrderInput Input(string name = "测试报修人", int categoryId = 1,
        RepairPriority priority = RepairPriority.Normal, string location = "测试 A-101",
        string description = "水龙头漏水") =>
        new(name, "00000000000", location, categoryId, description, priority);

    [Fact]
    public async Task InitializationCreatesFourTablesAndFiveOriginalCategoriesWithoutDuplicates()
    {
        using var test = new TestDatabase();
        test.Get<DatabaseInitializer>().Initialize();
        Assert.True(File.Exists(test.FilePath));
        var categories = await test.Get<IRepairOrderService>().GetCategoriesAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(new[] { "水电", "家具门窗", "灯具电路", "电子设备", "其他" }, categories.Select(x => x.Name));
        Assert.Empty(await test.Get<IRepairOrderService>().SearchAsync(new(), cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal(AppTheme.System, await test.Get<ISettingsService>().GetThemeAsync(cancellationToken: TestContext.Current.CancellationToken));
        await using var db = test.Get<IDbContextFactory<RepairDbContext>>().CreateDbContext();
        Assert.Equal(1, await db.AppSettings.CountAsync(cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal(0, await db.RepairStatusHistories.CountAsync(cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task CreateAssignsUniqueNumbersDefaultsAndFirstHistory()
    {
        using var test = new TestDatabase();
        var service = test.Get<IRepairOrderService>();
        var first = await service.CreateAsync(Input(name: "  测试报修人  "), cancellationToken: TestContext.Current.CancellationToken);
        var second = await service.CreateAsync(Input(), cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotEqual(first.Number, second.Number);
        Assert.StartsWith("BX", first.Number);
        Assert.True(first.Number.Length <= 32);
        Assert.Equal("测试报修人", first.ReporterName);
        Assert.Equal(RepairStatus.Pending, first.Status);
        Assert.Equal(RepairPriority.Normal, first.Priority);
        Assert.Null(first.CompletedAtUtc);
        var history = Assert.Single(await service.GetHistoryAsync(first.Id, cancellationToken: TestContext.Current.CancellationToken));
        Assert.Null(history.FromStatus);
        Assert.Equal(RepairStatus.Pending, history.ToStatus);
        var saved = await service.GetByIdAsync(first.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(saved);
        Assert.Equal("水电", saved.Category?.Name);
        Assert.Equal(DateTimeKind.Utc, saved.CreatedAtUtc.Kind);
    }

    [Fact]
    public async Task UpdatePreservesNumberStatusAndCreationTimeAndDeleteCascades()
    {
        using var test = new TestDatabase();
        var service = test.Get<IRepairOrderService>();
        var created = await service.CreateAsync(Input(), cancellationToken: TestContext.Current.CancellationToken);
        await service.ChangeStatusAsync(created.Id, RepairStatus.InProgress, cancellationToken: TestContext.Current.CancellationToken);
        var updated = await service.UpdateAsync(created.Id,
            Input(name: "更新姓名", categoryId: 2, priority: RepairPriority.High), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(created.Number, updated.Number);
        Assert.Equal(created.CreatedAtUtc, updated.CreatedAtUtc);
        Assert.Equal(RepairStatus.InProgress, updated.Status);
        Assert.Equal("更新姓名", updated.ReporterName);
        Assert.Equal("家具门窗", updated.Category?.Name);
        Assert.Equal(RepairPriority.High, updated.Priority);
        Assert.Equal(2, (await service.GetHistoryAsync(created.Id, cancellationToken: TestContext.Current.CancellationToken)).Count);
        await service.DeleteAsync(created.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Null(await service.GetByIdAsync(created.Id, cancellationToken: TestContext.Current.CancellationToken));
        await using var db = test.Get<IDbContextFactory<RepairDbContext>>().CreateDbContext();
        Assert.False(await db.RepairStatusHistories.AnyAsync(x => x.RepairOrderId == created.Id, cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task MissingOrdersReturnNullOrClearlyFailMutations()
    {
        using var test = new TestDatabase();
        var service = test.Get<IRepairOrderService>();
        Assert.Null(await service.GetByIdAsync(9999, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.UpdateAsync(9999, Input(), cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.DeleteAsync(9999, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.ChangeStatusAsync(9999, RepairStatus.InProgress, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => service.GetHistoryAsync(9999, cancellationToken: TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("name")]
    [InlineData("phone")]
    [InlineData("shortphone")]
    [InlineData("location")]
    [InlineData("description")]
    [InlineData("category")]
    [InlineData("missingcategory")]
    [InlineData("priority")]
    [InlineData("longdescription")]
    public async Task InvalidInputDoesNotCreateOrOverwriteOrders(string field)
    {
        using var test = new TestDatabase();
        var service = test.Get<IRepairOrderService>();
        var original = await service.CreateAsync(Input(), cancellationToken: TestContext.Current.CancellationToken);
        var invalid = field switch
        {
            "name" => Input() with { ReporterName = " " },
            "phone" => Input() with { Phone = "abcd" },
            "shortphone" => Input() with { Phone = "123" },
            "location" => Input() with { Location = "" },
            "description" => Input() with { Description = " " },
            "category" => Input() with { CategoryId = 0 },
            "missingcategory" => Input() with { CategoryId = 999 },
            "priority" => Input() with { Priority = (RepairPriority)99 },
            "longdescription" => Input() with { Description = new string('a', 2001) },
            _ => throw new ArgumentException(nameof(field))
        };
        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync(invalid, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateAsync(original.Id, invalid, cancellationToken: TestContext.Current.CancellationToken));
        var saved = Assert.Single(await service.SearchAsync(new(), cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal(original.Description, saved.Description);
        Assert.Equal(original.Number, saved.Number);
        Assert.Equal(original.Phone, saved.Phone);
    }

    [Fact]
    public async Task StatusChangesOnlyAllowForwardStepsAndAreAtomicWithHistory()
    {
        using var test = new TestDatabase();
        var service = test.Get<IRepairOrderService>();
        var order = await service.CreateAsync(Input(), cancellationToken: TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ChangeStatusAsync(order.Id, RepairStatus.Completed, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ChangeStatusAsync(order.Id, RepairStatus.Pending, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(() => service.ChangeStatusAsync(order.Id, (RepairStatus)99, cancellationToken: TestContext.Current.CancellationToken));
        Assert.Single(await service.GetHistoryAsync(order.Id, cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal(RepairStatus.Pending, (await service.GetByIdAsync(order.Id, cancellationToken: TestContext.Current.CancellationToken))!.Status);

        await service.ChangeStatusAsync(order.Id, RepairStatus.InProgress, "  已受理  ", cancellationToken: TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ChangeStatusAsync(order.Id, RepairStatus.Pending, cancellationToken: TestContext.Current.CancellationToken));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.ChangeStatusAsync(order.Id, RepairStatus.Completed, new string('x', 501), cancellationToken: TestContext.Current.CancellationToken));
        var done = await service.ChangeStatusAsync(order.Id, RepairStatus.Completed, "维修完成", cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(done.CompletedAtUtc);
        Assert.Equal(done.UpdatedAtUtc, done.CompletedAtUtc);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.ChangeStatusAsync(order.Id, RepairStatus.InProgress, cancellationToken: TestContext.Current.CancellationToken));
        var history = await service.GetHistoryAsync(order.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(new[] { RepairStatus.Pending, RepairStatus.InProgress, RepairStatus.Completed }, history.Select(x => x.ToStatus));
        Assert.Equal("已受理", history[1].Remark);
        Assert.Equal("维修完成", history[2].Remark);
        Assert.All(history, x => Assert.Equal(DateTimeKind.Utc, x.ChangedAtUtc.Kind));
        Assert.Equal(DateTimeKind.Utc, (await service.GetByIdAsync(order.Id, cancellationToken: TestContext.Current.CancellationToken))!.CompletedAtUtc!.Value.Kind);
    }

    [Fact]
    public async Task CombinedSearchAndLiteralKeywordAndSortingReturnCorrectRows()
    {
        using var test = new TestDatabase();
        var service = test.Get<IRepairOrderService>();
        var low = await service.CreateAsync(Input(name: "测试 Alice", priority: RepairPriority.Normal,
            location: "宿舍 A-101", description: "漏水 100%"), cancellationToken: TestContext.Current.CancellationToken);
        var high = await service.CreateAsync(Input(name: "测试 Bob", priority: RepairPriority.High,
            location: "宿舍 A-102"), cancellationToken: TestContext.Current.CancellationToken);
        var anotherCategory = await service.CreateAsync(Input(categoryId: 2, location: "宿舍 A-103"), cancellationToken: TestContext.Current.CancellationToken);
        await service.ChangeStatusAsync(anotherCategory.Id, RepairStatus.InProgress, cancellationToken: TestContext.Current.CancellationToken);

        var filtered = await service.SearchAsync(new RepairQuery(" 宿舍 ", 1, RepairStatus.Pending, RepairSort.PriorityHighest), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(new[] { high.Id, low.Id }, filtered.Select(x => x.Id));
        Assert.Equal(low.Id, Assert.Single(await service.SearchAsync(new RepairQuery("ALICE"), cancellationToken: TestContext.Current.CancellationToken)).Id);
        Assert.Equal(low.Id, Assert.Single(await service.SearchAsync(new RepairQuery("%"), cancellationToken: TestContext.Current.CancellationToken)).Id);
        Assert.Equal(low.Id, Assert.Single(await service.SearchAsync(new RepairQuery(low.Number), cancellationToken: TestContext.Current.CancellationToken)).Id);
        Assert.Equal(anotherCategory.Id, Assert.Single(await service.SearchAsync(new RepairQuery(Status: RepairStatus.InProgress), cancellationToken: TestContext.Current.CancellationToken)).Id);
        Assert.Empty(await service.SearchAsync(new RepairQuery(CategoryId: 2, Status: RepairStatus.Completed), cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal(new[] { low.Id, high.Id, anotherCategory.Id },
            (await service.SearchAsync(new RepairQuery(Sort: RepairSort.CreatedOldest), cancellationToken: TestContext.Current.CancellationToken)).Select(x => x.Id));
        Assert.Equal(new[] { anotherCategory.Id, high.Id, low.Id },
            (await service.SearchAsync(new RepairQuery(), cancellationToken: TestContext.Current.CancellationToken)).Select(x => x.Id));
        Assert.Equal(anotherCategory.Id, (await service.SearchAsync(new RepairQuery(Sort: RepairSort.Status), cancellationToken: TestContext.Current.CancellationToken))[^1].Id);
    }

    [Fact]
    public async Task StatisticsRefreshAfterCreateStatusChangeDeleteAndIncludeEmptyCategories()
    {
        using var test = new TestDatabase();
        var repair = test.Get<IRepairOrderService>();
        var statistics = test.Get<IStatisticsService>();
        var empty = await statistics.GetStatisticsAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(0, empty.Total);
        Assert.Equal(5, empty.Categories.Count);
        Assert.All(empty.Categories, x => Assert.Equal(0, x.Count));

        var first = await repair.CreateAsync(Input(categoryId: 1), cancellationToken: TestContext.Current.CancellationToken);
        var second = await repair.CreateAsync(Input(categoryId: 1), cancellationToken: TestContext.Current.CancellationToken);
        var third = await repair.CreateAsync(Input(categoryId: 2), cancellationToken: TestContext.Current.CancellationToken);
        await repair.ChangeStatusAsync(second.Id, RepairStatus.InProgress, cancellationToken: TestContext.Current.CancellationToken);
        await repair.ChangeStatusAsync(third.Id, RepairStatus.InProgress, cancellationToken: TestContext.Current.CancellationToken);
        await repair.ChangeStatusAsync(third.Id, RepairStatus.Completed, cancellationToken: TestContext.Current.CancellationToken);

        var summary = await statistics.GetStatisticsAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal((1, 1, 1, 3), (summary.Pending, summary.InProgress, summary.Completed, summary.Total));
        Assert.Equal(2, summary.Categories.Single(x => x.CategoryId == 1).Count);
        Assert.Equal(1, summary.Categories.Single(x => x.CategoryId == 2).Count);
        Assert.Equal(summary.Total, summary.Categories.Sum(x => x.Count));
        await repair.DeleteAsync(first.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(2, (await statistics.GetStatisticsAsync(cancellationToken: TestContext.Current.CancellationToken)).Total);
    }

    [Fact]
    public async Task DataAndSettingsSurviveFreshServiceProviderAndDatabaseConnections()
    {
        using var test = new TestDatabase();
        var service = test.Get<IRepairOrderService>();
        var created = await service.CreateAsync(Input(), cancellationToken: TestContext.Current.CancellationToken);
        await service.ChangeStatusAsync(created.Id, RepairStatus.InProgress, cancellationToken: TestContext.Current.CancellationToken);
        await test.Get<ISettingsService>().SetThemeAsync(AppTheme.Dark, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(test.FilePath, test.Get<ISettingsService>().DatabaseFilePath);

        // 释放旧容器，再初始化同一个磁盘 SQLite 文件；不复用旧 DbContext 或数据库连接。
        test.Services.Dispose();
        using var reopened = test.Open();
        var loaded = reopened.GetRequiredService<IRepairOrderService>();
        var order = await loaded.GetByIdAsync(created.Id, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(order);
        Assert.Equal(created.Number, order.Number);
        Assert.Equal(RepairStatus.InProgress, order.Status);
        Assert.Equal(2, (await loaded.GetHistoryAsync(created.Id, cancellationToken: TestContext.Current.CancellationToken)).Count);
        Assert.Equal(5, (await loaded.GetCategoriesAsync(cancellationToken: TestContext.Current.CancellationToken)).Count);
        Assert.Equal(AppTheme.Dark, await reopened.GetRequiredService<ISettingsService>().GetThemeAsync(cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DatabaseEnforcesUniqueOrderNumbersAndForeignKeys()
    {
        using var test = new TestDatabase();
        var repair = test.Get<IRepairOrderService>();
        var first = await repair.CreateAsync(Input(), cancellationToken: TestContext.Current.CancellationToken);
        var factory = test.Get<IDbContextFactory<RepairDbContext>>();
        await using (var db = factory.CreateDbContext())
        {
            db.RepairOrders.Add(new RepairOrder
            {
                Number = first.Number, ReporterName = "测试", Phone = "00000000000",
                Location = "测试", CategoryId = 1, Description = "测试"
            });
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(cancellationToken: TestContext.Current.CancellationToken));
        }
        await using (var db = factory.CreateDbContext())
        {
            db.RepairOrders.Add(new RepairOrder
            {
                Number = "INVALID-FK", ReporterName = "测试", Phone = "00000000000",
                Location = "测试", CategoryId = 999, Description = "测试"
            });
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(cancellationToken: TestContext.Current.CancellationToken));
        }
        await using (var db = factory.CreateDbContext())
        {
            var category = await db.RepairCategories.SingleAsync(x => x.Id == first.CategoryId, cancellationToken: TestContext.Current.CancellationToken);
            db.RepairCategories.Remove(category);
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(cancellationToken: TestContext.Current.CancellationToken));
        }
        Assert.Single(await repair.SearchAsync(new(), cancellationToken: TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DemoGenerationIsIdempotentNonDestructiveAndHasConsistentHistory()
    {
        using var test = new TestDatabase();
        var repair = test.Get<IRepairOrderService>();
        var real = await repair.CreateAsync(Input(), cancellationToken: TestContext.Current.CancellationToken);
        var demo = test.Get<IDemoDataService>();
        Assert.Equal(12, await demo.GenerateAsync(cancellationToken: TestContext.Current.CancellationToken));
        Assert.Equal(0, await demo.GenerateAsync(cancellationToken: TestContext.Current.CancellationToken));
        var all = await repair.SearchAsync(new(), cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(13, all.Count);
        Assert.NotNull(await repair.GetByIdAsync(real.Id, cancellationToken: TestContext.Current.CancellationToken));
        foreach (var order in all.Where(x => x.Number.StartsWith("DEMO-")))
        {
            Assert.Equal((int)order.Status + 1, (await repair.GetHistoryAsync(order.Id, cancellationToken: TestContext.Current.CancellationToken)).Count);
            Assert.Equal(order.Status == RepairStatus.Completed, order.CompletedAtUtc.HasValue);
            Assert.Equal("00000000000", order.Phone);
        }
        var stats = await test.Get<IStatisticsService>().GetStatisticsAsync(cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal((5, 4, 4), (stats.Pending, stats.InProgress, stats.Completed));
    }

    [Fact]
    public async Task CsvExportUsesFilterUtf8BomEscapingAndFormulaProtection()
    {
        using var test = new TestDatabase();
        var repair = test.Get<IRepairOrderService>();
        await repair.CreateAsync(Input(name: "=1+1", location: "示例,宿舍", description: "第一行\"引用\"\n第二行"), cancellationToken: TestContext.Current.CancellationToken);
        await repair.CreateAsync(Input(name: "不要导出", categoryId: 2), cancellationToken: TestContext.Current.CancellationToken);

        using var output = new MemoryStream();
        int count = await test.Get<ICsvExportService>().ExportAsync(new RepairQuery(CategoryId: 1), output, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal(1, count);
        Assert.True(output.CanWrite);
        byte[] bytes = output.ToArray();
        Assert.True(bytes.AsSpan().StartsWith(Encoding.UTF8.GetPreamble()));
        string csv = Encoding.UTF8.GetString(bytes);
        Assert.Contains("报修编号", csv);
        Assert.Contains("\"'=1+1\"", csv);
        Assert.Contains("\"示例,宿舍\"", csv);
        Assert.Contains("\"第一行\"\"引用\"\"\n第二行\"", csv);
        Assert.DoesNotContain("不要导出", csv);
    }
}
