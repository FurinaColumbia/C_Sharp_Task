using System.IO;
using Microsoft.EntityFrameworkCore;

namespace CampusRepair.Data;

/// <summary>首次运行建立数据库及固定初始数据；后续启动保留已有数据。</summary>
public sealed class DatabaseInitializer(IDbContextFactory<RepairDbContext> factory, string filePath)
{
    public string FilePath { get; } = filePath;

    public void Initialize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        using var db = factory.CreateDbContext();
        // 课程项目当前只有一版数据库结构。不会在启动时删除或重建用户数据库。
        // 若未来需调整已发布的表结构，应新增迁移方案，而非调用 EnsureDeleted。
        db.Database.EnsureCreated();

        // EnsureCreated 对已有其他表的文件不会自动补表；启动时明确发现不兼容结构。
        _ = db.RepairOrders.Any();
        _ = db.RepairCategories.Any();
        _ = db.RepairStatusHistories.Any();
        _ = db.AppSettings.Single(x => x.Id == 1);
    }
}
