using System.ComponentModel.DataAnnotations.Schema;
using CampusRepair.Models.Enums;

namespace CampusRepair.Models;

[Table("AppSettings")]
public class AppSettings
{
    // 本地应用仅使用 Id = 1 的一条设置记录。
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int Id { get; set; } = 1;
    public AppTheme Theme { get; set; } = AppTheme.System;
}
