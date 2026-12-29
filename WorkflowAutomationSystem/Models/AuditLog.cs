namespace WorkflowAutomationSystem.Models;

public class AuditLog
{
    public int Id { get; set; }
    public string EntityName { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? Details { get; set; }

    public string? PerformedByUserId { get; set; }
    public ApplicationUser? PerformedByUser { get; set; }

    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
}