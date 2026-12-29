using WorkflowAutomationSystem.Models.Enums;

namespace WorkflowAutomationSystem.Models;

public class WorkflowRequest
{
    public int Id { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int WorkflowTemplateVersionId { get; set; }
    public WorkflowTemplateVersion WorkflowTemplateVersion { get; set; } = null!;

    public string RequesterId { get; set; } = string.Empty;
    public ApplicationUser Requester { get; set; } = null!;

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Draft;
    public int? CurrentStepInstanceId { get; set; }

    public DateTime SubmittedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastUpdatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? DueAtUtc { get; set; }

    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    public ICollection<WorkflowStepInstance> StepInstances { get; set; } = new List<WorkflowStepInstance>();
    public ICollection<WorkflowTask> Tasks { get; set; } = new List<WorkflowTask>();
    public ICollection<RequestAttachment> Attachments { get; set; } = new List<RequestAttachment>();
    public ICollection<WorkflowHistory> History { get; set; } = new List<WorkflowHistory>();
}