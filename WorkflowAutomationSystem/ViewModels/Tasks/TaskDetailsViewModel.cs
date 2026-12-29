namespace WorkflowAutomationSystem.ViewModels.Tasks;

public class TaskDetailsViewModel
{
    public int Id { get; set; }
    public int WorkflowRequestId { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string RequestTitle { get; set; } = string.Empty;
    public string? RequestDescription { get; set; }
    public string TemplateName { get; set; } = string.Empty;
    public string RequesterName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }

    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ProcessingNotes { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;

    public string? AssignedToName { get; set; }
    public string? AssignedToEmail { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public DateTime? DueAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public bool IsOverdue { get; set; }
    public bool CanStart { get; set; }
    public bool CanUpdateNotes { get; set; }
    public bool CanComplete { get; set; }

    public List<TaskAttachmentViewModel> Attachments { get; set; } = new();
}

public class TaskAttachmentViewModel
{
    public int Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedAtUtc { get; set; }
    public string UploadedByName { get; set; } = string.Empty;
}
