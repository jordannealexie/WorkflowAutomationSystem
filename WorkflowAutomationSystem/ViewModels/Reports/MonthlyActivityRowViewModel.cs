namespace WorkflowAutomationSystem.ViewModels.Reports;

public class MonthlyActivityRowViewModel
{
    public string MonthLabel { get; set; } = string.Empty;
    public int SubmittedCount { get; set; }
    public int CompletedCount { get; set; }
    public int RejectedCount { get; set; }
}
