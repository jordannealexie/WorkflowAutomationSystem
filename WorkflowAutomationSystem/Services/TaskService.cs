using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models.Enums;
using WorkflowAutomationSystem.ViewModels.Shared;
using WorkflowAutomationSystem.ViewModels.Tasks;

namespace WorkflowAutomationSystem.Services;

public class TaskService : ITaskService
{
    private readonly ApplicationDbContext _db;
    private readonly IWorkflowEngineService _engine;
    private readonly IAuditService _audit;

    public TaskService(
        ApplicationDbContext db,
        IWorkflowEngineService engine,
        IAuditService audit)
    {
        _db = db;
        _engine = engine;
        _audit = audit;
    }

    public async Task<PagedResult<TaskListItemViewModel>> GetPagedForUserAsync(
        string userId, bool isAdmin, string? search, string? status, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.WorkflowTasks
            .Include(t => t.WorkflowRequest)
            .Include(t => t.AssignedToUser)
            .Include(t => t.Department)
            .AsNoTracking()
            .AsQueryable();

        if (!isAdmin)
            query = query.Where(t => t.AssignedToUserId == userId);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t =>
                t.Title.Contains(term) ||
                t.WorkflowRequest.RequestNumber.Contains(term) ||
                t.WorkflowRequest.Title.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<WorkflowAutomationSystem.Models.Enums.TaskStatus>(status, true, out var parsed))
        {
            query = query.Where(t => t.Status == parsed);
        }

        var total = await query.CountAsync();
        var now = DateTime.UtcNow;

        var items = await query
            .OrderByDescending(t => t.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new TaskListItemViewModel
            {
                Id = t.Id,
                WorkflowRequestId = t.WorkflowRequestId,
                RequestNumber = t.WorkflowRequest.RequestNumber,
                RequestTitle = t.WorkflowRequest.Title,
                Title = t.Title,
                Description = t.Description,
                Status = t.Status.ToString(),
                Priority = t.Priority.ToString(),
                AssignedToName = t.AssignedToUser != null ? t.AssignedToUser.FullName : null,
                DepartmentName = t.Department != null ? t.Department.Name : null,
                CreatedAtUtc = t.CreatedAtUtc,
                DueAtUtc = t.DueAtUtc,
                CompletedAtUtc = t.CompletedAtUtc,
                IsOverdue = (t.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Pending ||
                             t.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.InProgress)
                            && t.DueAtUtc.HasValue && t.DueAtUtc.Value < now
            })
            .ToListAsync();

        return PagedResult<TaskListItemViewModel>.Create(items, total, page, pageSize);
    }

    public async Task<TaskDetailsViewModel?> GetDetailsAsync(int taskId, string userId, bool isAdmin)
    {
        var task = await _db.WorkflowTasks
            .Include(t => t.WorkflowRequest)
                .ThenInclude(r => r.WorkflowTemplateVersion)
                    .ThenInclude(v => v.WorkflowTemplate)
            .Include(t => t.WorkflowRequest)
                .ThenInclude(r => r.Requester)
            .Include(t => t.WorkflowRequest)
                .ThenInclude(r => r.Department)
            .Include(t => t.WorkflowRequest)
                .ThenInclude(r => r.Attachments)
                    .ThenInclude(a => a.UploadedByUser)
            .Include(t => t.AssignedToUser)
            .Include(t => t.Department)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == taskId);

        if (task is null)
            return null;

        if (!isAdmin && task.AssignedToUserId != userId)
            return null;

        var now = DateTime.UtcNow;
        var isOverdue = (task.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Pending ||
                         task.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.InProgress)
                        && task.DueAtUtc.HasValue && task.DueAtUtc.Value < now;

        return new TaskDetailsViewModel
        {
            Id = task.Id,
            WorkflowRequestId = task.WorkflowRequestId,
            RequestNumber = task.WorkflowRequest.RequestNumber,
            RequestTitle = task.WorkflowRequest.Title,
            RequestDescription = task.WorkflowRequest.Description,
            TemplateName = task.WorkflowRequest.WorkflowTemplateVersion.WorkflowTemplate.Name,
            RequesterName = task.WorkflowRequest.Requester.FullName,
            DepartmentName = task.WorkflowRequest.Department?.Name,
            Title = task.Title,
            Description = task.Description,
            ProcessingNotes = task.ProcessingNotes,
            Status = task.Status.ToString(),
            Priority = task.Priority.ToString(),
            AssignedToName = task.AssignedToUser?.FullName,
            AssignedToEmail = task.AssignedToUser?.Email,
            CreatedAtUtc = task.CreatedAtUtc,
            DueAtUtc = task.DueAtUtc,
            CompletedAtUtc = task.CompletedAtUtc,
            IsOverdue = isOverdue,
            CanStart = task.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Pending,
            CanUpdateNotes = task.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.InProgress,
            CanComplete = task.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Pending ||
                          task.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.InProgress,
            Attachments = task.WorkflowRequest.Attachments
                .OrderByDescending(a => a.UploadedAtUtc)
                .Select(a => new TaskAttachmentViewModel
                {
                    Id = a.Id,
                    OriginalFileName = a.OriginalFileName,
                    FileSizeBytes = a.FileSizeBytes,
                    UploadedAtUtc = a.UploadedAtUtc,
                    UploadedByName = a.UploadedByUser.FullName
                })
                .ToList()
        };
    }

    public async Task<(bool Success, string? Error)> StartAsync(
        int taskId, string userId, string userName, bool isAdmin)
    {
        var task = await _db.WorkflowTasks.FirstOrDefaultAsync(t => t.Id == taskId);
        if (task is null)
            return (false, "Task not found.");

        if (!isAdmin && task.AssignedToUserId != userId)
            return (false, "You are not authorized to start this task.");

        if (task.Status != WorkflowAutomationSystem.Models.Enums.TaskStatus.Pending)
            return (false, $"Only pending tasks can be started (current status: {task.Status}).");

        task.Status = WorkflowAutomationSystem.Models.Enums.TaskStatus.InProgress;
        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            nameof(Models.WorkflowTask),
            task.Id.ToString(),
            "TaskStarted",
            $"Task '{task.Title}' started by {userName}.",
            userId);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> UpdateNotesAsync(
        int taskId, string? notes, string userId, bool isAdmin)
    {
        var task = await _db.WorkflowTasks.FirstOrDefaultAsync(t => t.Id == taskId);
        if (task is null)
            return (false, "Task not found.");

        if (!isAdmin && task.AssignedToUserId != userId)
            return (false, "You are not authorized to update this task.");

        if (task.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Completed ||
            task.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Cancelled)
            return (false, "Completed or cancelled tasks cannot be modified.");

        task.ProcessingNotes = notes?.Trim();
        await _db.SaveChangesAsync();

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> CompleteAsync(
        int taskId, string? processingNotes, string userId, string userName, bool isAdmin)
    {
        var task = await _db.WorkflowTasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == taskId);
        if (task is null)
            return (false, "Task not found.");

        if (!isAdmin && task.AssignedToUserId != userId)
            return (false, "You are not authorized to complete this task.");

        if (task.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Completed)
            return (false, "Task is already completed.");

        if (task.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Cancelled)
            return (false, "Task is cancelled.");

        return await _engine.CompleteTaskAsync(taskId, userId, userName, processingNotes);
    }
}
