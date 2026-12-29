namespace WorkflowAutomationSystem.ViewModels.Reports;

public class ReportFilterViewModel
{
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public int? DepartmentId { get; set; }
    public string? Status { get; set; }
    public int? WorkflowTemplateId { get; set; }
    public string? AssignedUserId { get; set; }
}
