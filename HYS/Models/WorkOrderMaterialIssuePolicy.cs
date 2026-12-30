namespace HYS.Models;

public enum WorkOrderMaterialIssueTiming
{
    OnSave = 1,
    OnClose = 2,
}

public sealed class WorkOrderMaterialIssuePolicy
{
    public const int SingletonId = 1;

    public int Id { get; set; } = SingletonId;
    public WorkOrderMaterialIssueTiming Timing { get; set; } = WorkOrderMaterialIssueTiming.OnSave;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
