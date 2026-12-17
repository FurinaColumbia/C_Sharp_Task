using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CampusRepair.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace CampusRepair.Models;

[Table("RepairOrders")]
[Index(nameof(Number), IsUnique = true)]
public class RepairOrder
{
    public int Id { get; set; }

    [Required, MaxLength(32)]
    public string Number { get; set; } = string.Empty;

    [Required, MaxLength(50)]
    public string ReporterName { get; set; } = string.Empty;

    [Required, MaxLength(30)]
    public string Phone { get; set; } = string.Empty;

    [Required, MaxLength(200)]
    public string Location { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public RepairCategory? Category { get; set; }

    [Required, MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    public RepairPriority Priority { get; set; } = RepairPriority.Normal;
    public RepairStatus Status { get; set; } = RepairStatus.Pending;

    // 统一使用 UTC 存储，界面显示时转换为本地时间。
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAtUtc { get; set; }

    public ICollection<RepairStatusHistory> StatusHistories { get; set; }
        = new List<RepairStatusHistory>();
}
