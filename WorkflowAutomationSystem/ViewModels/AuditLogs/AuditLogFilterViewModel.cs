namespace WorkflowAutomationSystem.ViewModels.AuditLogs;

public class AuditLogFilterViewModel
{
    public string? Search { get; set; }
    public string? EntityName { get; set; }
    public string? Action { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public string? PerformedByUserId { get; set; }
}
