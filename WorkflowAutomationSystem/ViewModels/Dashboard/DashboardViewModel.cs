namespace WorkflowAutomationSystem.ViewModels.Dashboard;

public class DashboardViewModel
{
    // KPI cards
    public int TotalRequests { get; set; }
    public int PendingRequests { get; set; }
    public int ApprovedRequests { get; set; }
    public int RejectedRequests { get; set; }
    public int CompletedRequests { get; set; }
    public int OverdueRequests { get; set; }
    public int PendingApprovals { get; set; }
    public int AssignedTasks { get; set; }
    public double AverageProcessingHours { get; set; }

    // Chart data
    public List<ChartPoint> RequestsByStatus { get; set; } = new();
    public List<ChartPoint> RequestsByDepartment { get; set; } = new();
    public List<ChartPoint> MonthlyTrend { get; set; } = new();
    public List<ChartPoint> WorkflowCompletionStats { get; set; } = new();

    // Recent activity
    public List<DashboardRequestRow> RecentRequests { get; set; } = new();
    public List<DashboardTaskRow> RecentTasks { get; set; } = new();

    public string ScopeLabel { get; set; } = "All Requests";
}

public class ChartPoint
{
    public string Label { get; set; } = string.Empty;
    public double Value { get; set; }
}

public class DashboardRequestRow
{
    public int Id { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string RequesterName { get; set; } = string.Empty;
    public DateTime SubmittedAtUtc { get; set; }
}

public class DashboardTaskRow
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public DateTime? DueAtUtc { get; set; }
}