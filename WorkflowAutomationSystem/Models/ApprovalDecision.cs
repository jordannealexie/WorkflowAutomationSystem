using WorkflowAutomationSystem.Models.Enums;

namespace WorkflowAutomationSystem.Models;

public class ApprovalDecision
{
    public int Id { get; set; }
    public int WorkflowStepInstanceId { get; set; }
    public WorkflowStepInstance WorkflowStepInstance { get; set; } = null!;

    public string DecidedByUserId { get; set; } = string.Empty;
    public ApplicationUser DecidedByUser { get; set; } = null!;

    public ApprovalDecisionType Decision { get; set; }
    public string? Comments { get; set; }
    public DateTime DecidedAtUtc { get; set; } = DateTime.UtcNow;
}