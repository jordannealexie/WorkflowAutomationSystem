namespace WorkflowAutomationSystem.ViewModels.Reports;

public class ReportsIndexViewModel
{
    public ReportFilterViewModel Filter { get; set; } = new();
    public ReportSummaryViewModel Summary { get; set; } = new();
    public List<DepartmentPerformanceRowViewModel> Departments { get; set; } = new();
    public List<MonthlyActivityRowViewModel> MonthlyActivity { get; set; } = new();
    public List<UserPerformanceRowViewModel> UserPerformance { get; set; } = new();

    public List<ReportRequestRowViewModel> Requests { get; set; } = new();

    // Dropdown data
    public List<(int Id, string Name)> AvailableDepartments { get; set; } = new();
    public List<(int Id, string Name)> AvailableTemplates { get; set; } = new();
    public List<(string Id, string Name)> AvailableUsers { get; set; } = new();
}

public class ReportRequestRowViewModel
{
    public int Id { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public string? DepartmentName { get; set; }
    public string RequesterName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime SubmittedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public double? HoursToComplete { get; set; }
}
