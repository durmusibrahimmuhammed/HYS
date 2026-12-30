using System.ComponentModel.DataAnnotations.Schema;

namespace HYS.Models;

public sealed class WorkOrderPersonnelLine
{
    public int Id { get; set; }

    public int WorkOrderId { get; set; }
    public WorkOrder WorkOrder { get; set; } = null!;

    public int PersonnelId { get; set; }
    public Personnel Personnel { get; set; } = null!;

    [Column(TypeName = "decimal(8,2)")]
    public decimal? HoursWorked { get; set; }

    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
