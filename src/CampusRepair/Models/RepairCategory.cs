using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace CampusRepair.Models;

[Table("RepairCategories")]
[Index(nameof(Name), IsUnique = true)]
public class RepairCategory
{
    public int Id { get; set; }

    [Required, MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    public ICollection<RepairOrder> Orders { get; set; } = new List<RepairOrder>();
}
