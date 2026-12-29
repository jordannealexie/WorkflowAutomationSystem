namespace WorkflowAutomationSystem.Models;

public class WorkflowHistory
{
    public int Id { get; set; }
    public int WorkflowRequestId { get; set; }
    public WorkflowRequest WorkflowRequest { get; set; } = null!;

    public string Action { get; set; } = string.Empty;
    public string? PreviousStatus { get; set; }
    public string? NewStatus { get; set; }

    public string? PerformedByUserId { get; set; }
    public ApplicationUser? PerformedByUser { get; set; }

    public string? Comments { get; set; }
    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
}