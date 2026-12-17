using System.IO;
using CampusRepair.Data;
using CampusRepair.Services.Contracts;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CampusRepair.Services;

public static class BackendServiceRegistration
{
    /// <summary>注册后端服务，databasePath 可用于将测试数据库与真实数据隔离。</summary>
    public static IServiceCollection AddCampusRepairBackend(this IServiceCollection services, string? databasePath = null)
    {
        string path = Path.GetFullPath(databasePath ?? DatabasePaths.FilePath);
        var connection = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            ForeignKeys = true,
            DefaultTimeout = 15,
            Pooling = false
        };

        services.AddDbContextFactory<RepairDbContext>(options => options.UseSqlite(connection.ToString()));
        services.AddSingleton(provider =>
            new DatabaseInitializer(provider.GetRequiredService<IDbContextFactory<RepairDbContext>>(), path));
        services.AddSingleton<IRepairOrderService, RepairOrderService>();
        services.AddSingleton<IStatisticsService, StatisticsService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<ICsvExportService, CsvExportService>();
        services.AddSingleton<IDemoDataService, DemoDataService>();
        return services;
    }
}
