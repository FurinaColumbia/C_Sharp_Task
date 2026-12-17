using CampusRepair.Models;
using CampusRepair.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CampusRepair.Data;

public sealed class RepairDbContext(DbContextOptions<RepairDbContext> options) : DbContext(options)
{
    public DbSet<RepairOrder> RepairOrders => Set<RepairOrder>();
    public DbSet<RepairCategory> RepairCategories => Set<RepairCategory>();
    public DbSet<RepairStatusHistory> RepairStatusHistories => Set<RepairStatusHistory>();
    public DbSet<AppSettings> AppSettings => Set<AppSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // SQLite 读取 DateTime 时不保留 Kind；读回时还原 UTC。
        var utc = new ValueConverter<DateTime, DateTime>(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        modelBuilder.Entity<RepairCategory>(category =>
        {
            category.HasData(
                new { Id = 1, Name = "水电" },
                new { Id = 2, Name = "家具门窗" },
                new { Id = 3, Name = "灯具电路" },
                new { Id = 4, Name = "电子设备" },
                new { Id = 5, Name = "其他" });
        });

        modelBuilder.Entity<RepairOrder>(order =>
        {
            order.HasOne(x => x.Category)
                .WithMany(x => x.Orders)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            order.HasMany(x => x.StatusHistories)
                .WithOne(x => x.RepairOrder)
                .HasForeignKey(x => x.RepairOrderId)
                .OnDelete(DeleteBehavior.Cascade);
            order.HasIndex(x => x.CreatedAtUtc);
            order.HasIndex(x => new { x.Status, x.CategoryId });
            order.Property(x => x.CreatedAtUtc).HasConversion(utc);
            order.Property(x => x.UpdatedAtUtc).HasConversion(utc).IsConcurrencyToken();
            order.Property(x => x.CompletedAtUtc).HasConversion(utc);
            order.Property(x => x.Status).IsConcurrencyToken();
            order.ToTable("RepairOrders", table =>
            {
                table.HasCheckConstraint("CK_RepairOrders_Status", "[Status] IN (0, 1, 2)");
                table.HasCheckConstraint("CK_RepairOrders_Priority", "[Priority] IN (0, 1, 2)");
                table.HasCheckConstraint("CK_RepairOrders_CompletedAt",
                    "([Status] = 2 AND [CompletedAtUtc] IS NOT NULL) OR ([Status] <> 2 AND [CompletedAtUtc] IS NULL)");
            });
        });

        modelBuilder.Entity<RepairStatusHistory>(history =>
        {
            history.Property(x => x.ChangedAtUtc).HasConversion(utc);
            history.HasIndex(x => new { x.RepairOrderId, x.ChangedAtUtc });
            history.ToTable("RepairStatusHistories", table =>
                table.HasCheckConstraint("CK_RepairStatusHistories_Transition",
                    "([FromStatus] IS NULL AND [ToStatus] = 0) OR " +
                    "([FromStatus] IS NOT NULL AND [FromStatus] = 0 AND [ToStatus] = 1) OR " +
                    "([FromStatus] IS NOT NULL AND [FromStatus] = 1 AND [ToStatus] = 2)"));
        });

        modelBuilder.Entity<AppSettings>(settings =>
        {
            settings.HasData(new { Id = 1, Theme = AppTheme.System });
            settings.ToTable("AppSettings", table =>
            {
                table.HasCheckConstraint("CK_AppSettings_Singleton", "[Id] = 1");
                table.HasCheckConstraint("CK_AppSettings_Theme", "[Theme] IN (0, 1, 2)");
            });
        });
    }
}
