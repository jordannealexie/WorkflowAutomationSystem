using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.Models.Enums;
using WorkflowAutomationSystem.ViewModels.Dashboard;

namespace WorkflowAutomationSystem.Services;

/// <summary>
/// Builds dashboard statistics directly from SQL Server via EF Core.
/// Visibility scope:
///  - Administrator: all requests
///  - Manager: requests that have a step instance assigned to them
///  - IT Staff: tasks assigned to them (and related requests)
///  - Employee: requests they submitted
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _db;

    public DashboardService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardViewModel> GetDashboardAsync(
        string userId, bool isAdmin, bool isManager, bool isITStaff)
    {
        var vm = new DashboardViewModel();

        IQueryable<WorkflowRequest> requestQuery = _db.WorkflowRequests
            .Include(r => r.Requester)
            .Include(r => r.Department)
            .AsNoTracking();

        if (isAdmin)
        {
            vm.ScopeLabel = "All Requests";
        }
        else if (isManager)
        {
            vm.ScopeLabel = "Requests in My Approval Scope";
            requestQuery = requestQuery.Where(r =>
                r.StepInstances.Any(s => s.AssignedToUserId == userId) || r.RequesterId == userId);
        }
        else if (isITStaff)
        {
            vm.ScopeLabel = "Requests in My Task Scope";
            requestQuery = requestQuery.Where(r =>
                r.Tasks.Any(t => t.AssignedToUserId == userId) || r.RequesterId == userId);
        }
        else
        {
            vm.ScopeLabel = "My Requests";
            requestQuery = requestQuery.Where(r => r.RequesterId == userId);
        }

        var requests = await requestQuery.ToListAsync();
        var now = DateTime.UtcNow;

        vm.TotalRequests = requests.Count;
        vm.PendingRequests = requests.Count(r => r.Status == RequestStatus.PendingApproval || r.Status == RequestStatus.InProgress);
        vm.ApprovedRequests = requests.Count(r => r.Status == RequestStatus.InProgress || r.Status == RequestStatus.Completed);
        vm.RejectedRequests = requests.Count(r => r.Status == RequestStatus.Rejected);
        vm.CompletedRequests = requests.Count(r => r.Status == RequestStatus.Completed);
        vm.OverdueRequests = requests.Count(r =>
            (r.Status == RequestStatus.PendingApproval || r.Status == RequestStatus.InProgress)
            && r.DueAtUtc.HasValue && r.DueAtUtc.Value < now);

        // Pending approvals for this manager/user
        vm.PendingApprovals = await _db.WorkflowStepInstances
            .Where(s => s.AssignedToUserId == userId && s.Status == StepInstanceStatus.Pending)
            .CountAsync();

        // Assigned tasks for this user (fully qualified to avoid TaskStatus ambiguity)
        vm.AssignedTasks = await _db.WorkflowTasks
            .Where(t => t.AssignedToUserId == userId
                        && (t.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Pending
                            || t.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.InProgress))
            .CountAsync();

        // Average processing time in hours for completed requests
        var completed = requests.Where(r => r.CompletedAtUtc.HasValue).ToList();
        vm.AverageProcessingHours = completed.Any()
            ? Math.Round(completed.Average(r => (r.CompletedAtUtc!.Value - r.SubmittedAtUtc).TotalHours), 1)
            : 0;

        // Requests by status
        vm.RequestsByStatus = Enum.GetValues<RequestStatus>()
            .Select(s => new ChartPoint
            {
                Label = s.ToString(),
                Value = requests.Count(r => r.Status == s)
            })
            .Where(p => p.Value > 0)
            .ToList();

        // Requests by department
        vm.RequestsByDepartment = requests
            .GroupBy(r => r.Department?.Name ?? "Unassigned")
            .Select(g => new ChartPoint { Label = g.Key, Value = g.Count() })
            .OrderByDescending(p => p.Value)
            .ToList();

        // Monthly request trend (last 6 months)
        var sixMonthsAgo = new DateTime(now.Year, now.Month, 1).AddMonths(-5);
        vm.MonthlyTrend = Enumerable.Range(0, 6)
            .Select(i => sixMonthsAgo.AddMonths(i))
            .Select(month => new ChartPoint
            {
                Label = month.ToString("MMM yyyy"),
                Value = requests.Count(r => r.SubmittedAtUtc.Year == month.Year && r.SubmittedAtUtc.Month == month.Month)
            })
            .ToList();

        // Workflow completion stats
        vm.WorkflowCompletionStats = new List<ChartPoint>
        {
            new() { Label = "Completed", Value = vm.CompletedRequests },
            new() { Label = "In Progress", Value = requests.Count(r => r.Status == RequestStatus.InProgress) },
            new() { Label = "Pending Approval", Value = requests.Count(r => r.Status == RequestStatus.PendingApproval) },
            new() { Label = "Rejected", Value = vm.RejectedRequests }
        };

        // Recent requests (top 6 by submission date)
        vm.RecentRequests = requests
            .OrderByDescending(r => r.SubmittedAtUtc)
            .Take(6)
            .Select(r => new DashboardRequestRow
            {
                Id = r.Id,
                RequestNumber = r.RequestNumber,
                Title = r.Title,
                Status = r.Status.ToString(),
                RequesterName = r.Requester?.FullName ?? r.RequesterId,
                SubmittedAtUtc = r.SubmittedAtUtc
            })
            .ToList();

        // Recent tasks for this user
        vm.RecentTasks = await _db.WorkflowTasks
            .Where(t => t.AssignedToUserId == userId)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Take(5)
            .Select(t => new DashboardTaskRow
            {
                Id = t.Id,
                Title = t.Title,
                Status = t.Status.ToString(),
                Priority = t.Priority.ToString(),
                DueAtUtc = t.DueAtUtc
            })
            .ToListAsync();

        return vm;
    }
}