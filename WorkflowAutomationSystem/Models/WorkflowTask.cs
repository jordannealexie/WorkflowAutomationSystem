using WorkflowAutomationSystem.Models.Enums;

namespace WorkflowAutomationSystem.Models;

public class WorkflowTask
{
    public int Id { get; set; }
    public int WorkflowRequestId { get; set; }
    public WorkflowRequest WorkflowRequest { get; set; } = null!;

    public int? WorkflowStepInstanceId { get; set; }
    public WorkflowStepInstance? WorkflowStepInstance { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public string? AssignedToUserId { get; set; }
    public ApplicationUser? AssignedToUser { get; set; }

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public TaskPriority Priority { get; set; } = TaskPriority.Normal;
    public WorkflowAutomationSystem.Models.Enums.TaskStatus Status { get; set; } = WorkflowAutomationSystem.Models.Enums.TaskStatus.Pending;
    public string? ProcessingNotes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? DueAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}