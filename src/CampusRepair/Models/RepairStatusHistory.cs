using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using CampusRepair.Models.Enums;

namespace CampusRepair.Models;

[Table("RepairStatusHistories")]
public class RepairStatusHistory
{
    public int Id { get; set; }
    public int RepairOrderId { get; set; }
    public RepairOrder? RepairOrder { get; set; }

    // 首次登记时没有旧状态。
    public RepairStatus? FromStatus { get; set; }
    public RepairStatus ToStatus { get; set; }
    public DateTime ChangedAtUtc { get; set; } = DateTime.UtcNow;

    [MaxLength(500)]
    public string? Remark { get; set; }
}
