using WorkflowAutomationSystem.Models.Enums;

namespace WorkflowAutomationSystem.Models;

public class WorkflowStepInstance
{
    public int Id { get; set; }
    public int WorkflowRequestId { get; set; }
    public WorkflowRequest WorkflowRequest { get; set; } = null!;

    public int WorkflowStepDefinitionId { get; set; }
    public WorkflowStepDefinition WorkflowStepDefinition { get; set; } = null!;

    public StepInstanceStatus Status { get; set; } = StepInstanceStatus.Pending;

    public string? AssignedToUserId { get; set; }
    public ApplicationUser? AssignedToUser { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DueAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ApprovalDecision? ApprovalDecision { get; set; }
    public WorkflowTask? Task { get; set; }
}