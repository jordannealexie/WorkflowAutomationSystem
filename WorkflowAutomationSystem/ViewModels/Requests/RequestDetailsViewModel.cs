namespace WorkflowAutomationSystem.ViewModels.Requests;

public class RequestDetailsViewModel
{
    public int Id { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }

    public string TemplateName { get; set; } = string.Empty;
    public int TemplateVersionNumber { get; set; }
    public string? DepartmentName { get; set; }

    public string RequesterName { get; set; } = string.Empty;
    public string RequesterEmail { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;
    public string? CurrentStepName { get; set; }

    public DateTime SubmittedAtUtc { get; set; }
    public DateTime? LastUpdatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime? DueAtUtc { get; set; }

    public bool CanCancel { get; set; }
    public bool CanRevise { get; set; }

    // Phase 9: approval panel
    public int? CurrentStepInstanceId { get; set; }
    public string? CurrentStepType { get; set; }
    public bool CurrentStepRequiresComment { get; set; }
    public string? CurrentStepInstructions { get; set; }
    public bool CanApprove { get; set; }

    public List<RequestStepTimelineItemViewModel> Steps { get; set; } = new();
    public List<RequestAttachmentViewModel> Attachments { get; set; } = new();
    public List<RequestHistoryViewModel> History { get; set; } = new();
}

public class RequestAttachmentViewModel
{
    public int Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTime UploadedAtUtc { get; set; }
    public string UploadedByName { get; set; } = string.Empty;
}

public class RequestHistoryViewModel
{
    public string Action { get; set; } = string.Empty;
    public string? PreviousStatus { get; set; }
    public string? NewStatus { get; set; }
    public string? PerformedByName { get; set; }
    public string? Comments { get; set; }
    public DateTime TimestampUtc { get; set; }
}