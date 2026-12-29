namespace WorkflowAutomationSystem.ViewModels.Approvals;

public class PendingApprovalListItemViewModel
{
    public int RequestId { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public string RequesterName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }

    public int StepInstanceId { get; set; }
    public string StepName { get; set; } = string.Empty;
    public int StepOrder { get; set; }
    public bool RequiresComment { get; set; }
    public string? Instructions { get; set; }

    public DateTime SubmittedAtUtc { get; set; }
    public DateTime? DueAtUtc { get; set; }
}
