namespace WorkflowAutomationSystem.ViewModels.AuditLogs;

public class AuditLogDetailsViewModel
{
    public int Id { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? Details { get; set; }
    public string? PerformedByUserId { get; set; }
    public string? PerformedByName { get; set; }
    public string? PerformedByEmail { get; set; }
    public DateTime TimestampUtc { get; set; }
}
