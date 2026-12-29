using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models.Enums;
using WorkflowAutomationSystem.ViewModels.Reports;

namespace WorkflowAutomationSystem.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;

    public ReportService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<ReportsIndexViewModel> BuildReportAsync(ReportFilterViewModel filter)
    {
        var requests = await ApplyRequestFilter(filter)
            .AsNoTracking()
            .Include(r => r.WorkflowTemplateVersion)
                .ThenInclude(v => v.WorkflowTemplate)
            .Include(r => r.Department)
            .Include(r => r.Requester)
            .ToListAsync();

        var now = DateTime.UtcNow;

        var summary = new ReportSummaryViewModel
        {
            TotalRequests = requests.Count,
            PendingApprovals = requests.Count(r => r.Status == RequestStatus.PendingApproval),
            InProgress = requests.Count(r => r.Status == RequestStatus.InProgress),
            Completed = requests.Count(r => r.Status == RequestStatus.Completed),
            Rejected = requests.Count(r => r.Status == RequestStatus.Rejected),
            Cancelled = requests.Count(r => r.Status == RequestStatus.Cancelled),
            Overdue = requests.Count(r =>
                (r.Status == RequestStatus.PendingApproval || r.Status == RequestStatus.InProgress || r.Status == RequestStatus.Overdue)
                && r.DueAtUtc.HasValue && r.DueAtUtc.Value < now),
            AverageCompletionHours = requests.Where(r => r.CompletedAtUtc.HasValue).Any()
                ? Math.Round(requests.Where(r => r.CompletedAtUtc.HasValue)
                    .Average(r => (r.CompletedAtUtc!.Value - r.SubmittedAtUtc).TotalHours), 2)
                : 0
        };

        var departments = requests
            .GroupBy(r => r.Department?.Name ?? "Unassigned")
            .Select(g => new DepartmentPerformanceRowViewModel
            {
                DepartmentName = g.Key,
                TotalRequests = g.Count(),
                CompletedRequests = g.Count(r => r.Status == RequestStatus.Completed),
                RejectedRequests = g.Count(r => r.Status == RequestStatus.Rejected),
                PendingRequests = g.Count(r => r.Status == RequestStatus.PendingApproval || r.Status == RequestStatus.InProgress || r.Status == RequestStatus.Overdue),
                AverageCompletionHours = g.Where(r => r.CompletedAtUtc.HasValue).Any()
                    ? Math.Round(g.Where(r => r.CompletedAtUtc.HasValue)
                        .Average(r => (r.CompletedAtUtc!.Value - r.SubmittedAtUtc).TotalHours), 2)
                    : 0
            })
            .OrderByDescending(d => d.TotalRequests)
            .ToList();

        var months = Enumerable.Range(0, 12)
            .Select(i => new DateTime(now.Year, now.Month, 1).AddMonths(-11 + i))
            .ToList();

        var monthly = months.Select(m => new MonthlyActivityRowViewModel
        {
            MonthLabel = m.ToString("MMM yyyy"),
            SubmittedCount = requests.Count(r => r.SubmittedAtUtc.Year == m.Year && r.SubmittedAtUtc.Month == m.Month),
            CompletedCount = requests.Count(r => r.CompletedAtUtc.HasValue && r.CompletedAtUtc.Value.Year == m.Year && r.CompletedAtUtc.Value.Month == m.Month),
            RejectedCount = requests.Count(r => r.Status == RequestStatus.Rejected && r.LastUpdatedAtUtc.HasValue && r.LastUpdatedAtUtc.Value.Year == m.Year && r.LastUpdatedAtUtc.Value.Month == m.Month)
        }).ToList();

        // User task performance (scoped to filtered request set)
        var filteredRequestIds = requests.Select(r => r.Id).ToList();

        var tasksQuery = _db.WorkflowTasks
            .Include(t => t.AssignedToUser)
            .AsNoTracking()
            .Where(t => filteredRequestIds.Contains(t.WorkflowRequestId));

        var tasks = await tasksQuery.ToListAsync();

        var userPerformance = tasks
            .Where(t => t.AssignedToUser != null)
            .GroupBy(t => new { t.AssignedToUserId, Name = t.AssignedToUser!.FullName, Email = t.AssignedToUser.Email ?? string.Empty })
            .Select(g => new UserPerformanceRowViewModel
            {
                UserName = g.Key.Name,
                Email = g.Key.Email,
                TotalTasks = g.Count(),
                CompletedTasks = g.Count(t => t.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Completed),
                InProgressTasks = g.Count(t => t.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.InProgress),
                PendingTasks = g.Count(t => t.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Pending),
                OverdueTasks = g.Count(t =>
                    (t.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Pending || t.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.InProgress)
                    && t.DueAtUtc.HasValue && t.DueAtUtc.Value < now)
            })
            .OrderByDescending(u => u.TotalTasks)
            .ToList();

        var requestRows = requests
            .OrderByDescending(r => r.SubmittedAtUtc)
            .Select(r => new ReportRequestRowViewModel
            {
                Id = r.Id,
                RequestNumber = r.RequestNumber,
                Title = r.Title,
                TemplateName = r.WorkflowTemplateVersion.WorkflowTemplate.Name,
                DepartmentName = r.Department?.Name,
                RequesterName = r.Requester.FullName,
                Status = r.Status.ToString(),
                SubmittedAtUtc = r.SubmittedAtUtc,
                CompletedAtUtc = r.CompletedAtUtc,
                HoursToComplete = r.CompletedAtUtc.HasValue
                    ? Math.Round((r.CompletedAtUtc.Value - r.SubmittedAtUtc).TotalHours, 2)
                    : (double?)null
            })
            .ToList();

        var model = new ReportsIndexViewModel
        {
            Filter = filter,
            Summary = summary,
            Departments = departments,
            MonthlyActivity = monthly,
            UserPerformance = userPerformance,
            Requests = requestRows,
            AvailableDepartments = await _db.Departments.AsNoTracking().OrderBy(d => d.Name).Select(d => ValueTuple.Create(d.Id, d.Name)).ToListAsync(),
            AvailableTemplates = await _db.WorkflowTemplates.AsNoTracking().OrderBy(t => t.Name).Select(t => ValueTuple.Create(t.Id, t.Name)).ToListAsync(),
            AvailableUsers = await _db.Users.AsNoTracking().Where(u => u.IsActive).OrderBy(u => u.FullName).Select(u => ValueTuple.Create(u.Id, u.FullName)).ToListAsync()
        };

        return model;
    }

    public async Task<List<ReportRequestRowViewModel>> GetFilteredRequestsAsync(ReportFilterViewModel filter)
    {
        var requests = await ApplyRequestFilter(filter)
            .AsNoTracking()
            .Include(r => r.WorkflowTemplateVersion)
                .ThenInclude(v => v.WorkflowTemplate)
            .Include(r => r.Department)
            .Include(r => r.Requester)
            .OrderByDescending(r => r.SubmittedAtUtc)
            .ToListAsync();

        return requests.Select(r => new ReportRequestRowViewModel
        {
            Id = r.Id,
            RequestNumber = r.RequestNumber,
            Title = r.Title,
            TemplateName = r.WorkflowTemplateVersion.WorkflowTemplate.Name,
            DepartmentName = r.Department?.Name,
            RequesterName = r.Requester.FullName,
            Status = r.Status.ToString(),
            SubmittedAtUtc = r.SubmittedAtUtc,
            CompletedAtUtc = r.CompletedAtUtc,
            HoursToComplete = r.CompletedAtUtc.HasValue
                ? Math.Round((r.CompletedAtUtc.Value - r.SubmittedAtUtc).TotalHours, 2)
                : (double?)null
        }).ToList();
    }

    private IQueryable<Models.WorkflowRequest> ApplyRequestFilter(ReportFilterViewModel filter)
    {
        var query = _db.WorkflowRequests.AsQueryable();

        if (filter.FromUtc.HasValue)
            query = query.Where(r => r.SubmittedAtUtc >= filter.FromUtc.Value);

        if (filter.ToUtc.HasValue)
            query = query.Where(r => r.SubmittedAtUtc <= filter.ToUtc.Value);

        if (filter.DepartmentId.HasValue)
            query = query.Where(r => r.DepartmentId == filter.DepartmentId);

        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            Enum.TryParse<RequestStatus>(filter.Status, true, out var parsedStatus))
            query = query.Where(r => r.Status == parsedStatus);

        if (filter.WorkflowTemplateId.HasValue)
            query = query.Where(r => r.WorkflowTemplateVersion.WorkflowTemplateId == filter.WorkflowTemplateId);

        if (!string.IsNullOrWhiteSpace(filter.AssignedUserId))
            query = query.Where(r =>
                r.StepInstances.Any(s => s.AssignedToUserId == filter.AssignedUserId) ||
                r.Tasks.Any(t => t.AssignedToUserId == filter.AssignedUserId));

        return query;
    }
}
