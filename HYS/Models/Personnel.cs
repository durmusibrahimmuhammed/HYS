using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HYS.Models;

public sealed class Personnel
{
    public int Id { get; set; }

    [MaxLength(40)]
    public string? PdksNumber { get; set; }

    [MaxLength(11)]
    public string? NationalId { get; set; }

    [Required, MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? WorkStyle { get; set; }

    [MaxLength(80)]
    public string? PayType { get; set; }

    [MaxLength(120)]
    public string? Project { get; set; }

    [MaxLength(120)]
    public string? Section { get; set; }

    [MaxLength(100)]
    public string? Department { get; set; }

    [MaxLength(100)]
    public string? GroupName { get; set; }

    [MaxLength(100)]
    public string? JobTitle { get; set; }

    [MaxLength(100)]
    public string? WeekOffDays { get; set; }

    public DateTime? EmploymentStartDate { get; set; }
    public DateTime? EmploymentEndDate { get; set; }

    public TimeSpan? WeekdayStartTime { get; set; }
    public TimeSpan? WeekdayEndTime { get; set; }
    public TimeSpan? SaturdayStartTime { get; set; }
    public TimeSpan? SaturdayEndTime { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? GrossMonthlySalary { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? GrossDailyPay { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? NetMonthlySalary { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? NetDailyPay { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
