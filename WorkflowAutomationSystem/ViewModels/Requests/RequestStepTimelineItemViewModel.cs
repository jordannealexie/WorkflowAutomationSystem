namespace WorkflowAutomationSystem.ViewModels.Requests;

public class RequestStepTimelineItemViewModel
{
    public int StepInstanceId { get; set; }
    public int Order { get; set; }
    public string StepName { get; set; } = string.Empty;
    public string StepType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? AssignedToName { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? DueAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? DecisionComments { get; set; }
}