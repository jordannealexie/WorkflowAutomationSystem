namespace WorkflowAutomationSystem.ViewModels.Requests;

public class RequestListViewModel
{
    public int Id { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public string Status { get; set; } = string.Empty;
    public string RequesterName { get; set; } = string.Empty;
    public DateTime SubmittedAtUtc { get; set; }
    public DateTime? DueAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public bool CanCancel { get; set; }
    public bool CanRevise { get; set; }
}