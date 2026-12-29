using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.Models.Enums;

namespace WorkflowAutomationSystem.BackgroundServices;

/// <summary>
/// Periodically marks active requests/tasks that passed their due date as overdue,
/// writes history/audit entries, and notifies the requester and current assignee.
/// </summary>
public class OverdueRequestWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OverdueRequestWorker> _logger;

    public OverdueRequestWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<OverdueRequestWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Wait a short moment after startup so the app finishes booting.
        await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOverdueAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "OverdueRequestWorker iteration failed.");
            }

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }

    private async Task ProcessOverdueAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notifications = scope.ServiceProvider.GetRequiredService<INotificationService>();
        var audit = scope.ServiceProvider.GetRequiredService<IAuditService>();

        var now = DateTime.UtcNow;

        // Requests past due and not yet marked overdue.
        var overdueRequests = await db.WorkflowRequests
            .Include(r => r.StepInstances)
            .Include(r => r.Tasks)
            .Where(r => (r.Status == RequestStatus.PendingApproval || r.Status == RequestStatus.InProgress)
                        && r.DueAtUtc.HasValue
                        && r.DueAtUtc.Value < now)
            .ToListAsync(ct);

        foreach (var request in overdueRequests)
        {
            var previousStatus = request.Status;
            request.Status = RequestStatus.Overdue;
            request.LastUpdatedAtUtc = DateTime.UtcNow;

            db.WorkflowHistories.Add(new WorkflowHistory
            {
                WorkflowRequestId = request.Id,
                Action = "RequestMarkedOverdue",
                PreviousStatus = previousStatus.ToString(),
                NewStatus = RequestStatus.Overdue.ToString(),
                Comments = "Automatically marked overdue.",
                TimestampUtc = DateTime.UtcNow
            });

            await notifications.CreateAsync(
                request.RequesterId,
                "Request overdue",
                $"Request {request.RequestNumber} has passed its due date.",
                request.Id,
                $"/Requests/Details/{request.Id}");

            var currentStep = request.StepInstances.FirstOrDefault(s => s.Id == request.CurrentStepInstanceId);
            if (currentStep?.AssignedToUserId is not null)
            {
                await notifications.CreateAsync(
                    currentStep.AssignedToUserId,
                    "Approval overdue",
                    $"Request {request.RequestNumber} assigned to you is overdue.",
                    request.Id,
                    $"/Requests/Details/{request.Id}");
            }

            await audit.LogAsync(
                nameof(WorkflowRequest),
                request.Id.ToString(),
                "RequestMarkedOverdue",
                $"Request {request.RequestNumber} marked overdue by background worker.",
                null);
        }

        // Tasks past due and not completed/cancelled.
        var overdueTasks = await db.WorkflowTasks
            .Where(t => (t.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Pending
                         || t.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.InProgress)
                        && t.DueAtUtc.HasValue
                        && t.DueAtUtc.Value < now)
            .ToListAsync(ct);

        foreach (var task in overdueTasks)
        {
            if (task.AssignedToUserId is not null)
            {
                await notifications.CreateAsync(
                    task.AssignedToUserId,
                    "Task overdue",
                    $"Task '{task.Title}' is past its due date.",
                    task.WorkflowRequestId,
                    $"/Tasks/Details/{task.Id}");
            }
        }

        await db.SaveChangesAsync(ct);
    }
}
