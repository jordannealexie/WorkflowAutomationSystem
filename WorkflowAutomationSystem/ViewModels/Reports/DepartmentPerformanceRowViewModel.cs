namespace WorkflowAutomationSystem.ViewModels.Reports;

public class DepartmentPerformanceRowViewModel
{
    public string DepartmentName { get; set; } = "Unassigned";
    public int TotalRequests { get; set; }
    public int CompletedRequests { get; set; }
    public int RejectedRequests { get; set; }
    public int PendingRequests { get; set; }
    public double AverageCompletionHours { get; set; }
}
