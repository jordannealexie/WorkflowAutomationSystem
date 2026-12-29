namespace WorkflowAutomationSystem.ViewModels.Reports;

public class ReportSummaryViewModel
{
    public int TotalRequests { get; set; }
    public int PendingApprovals { get; set; }
    public int InProgress { get; set; }
    public int Completed { get; set; }
    public int Rejected { get; set; }
    public int Overdue { get; set; }
    public int Cancelled { get; set; }
    public double AverageCompletionHours { get; set; }
}
