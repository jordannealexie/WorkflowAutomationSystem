namespace WorkflowAutomationSystem.ViewModels.Approvals;

public class ProcessedApprovalListItemViewModel
{
    public int DecisionId { get; set; }
    public int RequestId { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string RequestTitle { get; set; } = string.Empty;
    public string StepName { get; set; } = string.Empty;
    public string Decision { get; set; } = string.Empty;
    public string? Comments { get; set; }
    public DateTime DecidedAtUtc { get; set; }
}
