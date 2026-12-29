using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.Models.Enums;

namespace WorkflowAutomationSystem.Services;

public class WorkflowEngineService : IWorkflowEngineService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly INotificationService _notifications;
    private readonly IAuditService _audit;
    private readonly ILogger<WorkflowEngineService> _logger;

    public WorkflowEngineService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        INotificationService notifications,
        IAuditService audit,
        ILogger<WorkflowEngineService> logger)
    {
        _db = db;
        _userManager = userManager;
        _notifications = notifications;
        _audit = audit;
        _logger = logger;
    }

    public async Task<WorkflowStepInstance> StartWorkflowAsync(
        WorkflowRequest request,
        WorkflowTemplateVersion version,
        CancellationToken cancellationToken = default)
    {
        var firstStep = version.Steps.OrderBy(s => s.Order).FirstOrDefault();
        if (firstStep is null)
            throw new InvalidOperationException("Workflow version has no steps.");

        var stepInstance = new WorkflowStepInstance
        {
            WorkflowRequestId = request.Id,
            WorkflowStepDefinitionId = firstStep.Id,
            Status = StepInstanceStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow,
            DueAtUtc = firstStep.DueInDays.HasValue
                ? DateTime.UtcNow.AddDays(firstStep.DueInDays.Value)
                : null
        };

        if (firstStep.StepType == StepType.Approval)
            stepInstance.AssignedToUserId = await ResolveApproverAsync(firstStep, request.RequesterId, cancellationToken);

        request.StepInstances.Add(stepInstance);
        request.DueAtUtc = stepInstance.DueAtUtc ?? request.DueAtUtc;

        await _db.SaveChangesAsync(cancellationToken);

        request.CurrentStepInstanceId = stepInstance.Id;
        request.LastUpdatedAtUtc = DateTime.UtcNow;

        _db.WorkflowHistories.Add(new WorkflowHistory
        {
            WorkflowRequestId = request.Id,
            Action = "ApprovalAssigned",
            PreviousStatus = RequestStatus.PendingApproval.ToString(),
            NewStatus = RequestStatus.PendingApproval.ToString(),
            PerformedByUserId = request.RequesterId,
            Comments = $"Step '{firstStep.Name}' assigned.",
            TimestampUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);

        if (stepInstance.AssignedToUserId is not null)
        {
            await _notifications.CreateAsync(
                stepInstance.AssignedToUserId,
                "New approval assigned",
                $"Request {request.RequestNumber} requires your approval at step '{firstStep.Name}'.",
                request.Id,
                $"/Requests/Details/{request.Id}");
        }

        return stepInstance;
    }

    public async Task<(bool Success, string? Error)> ProcessApprovalAsync(
        int requestId,
        int stepInstanceId,
        ApprovalDecisionType decision,
        string? comments,
        string actingUserId,
        string actingUserFullName,
        CancellationToken cancellationToken = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);

        try
        {
            var request = await _db.WorkflowRequests
                .Include(r => r.StepInstances)
                    .ThenInclude(s => s.WorkflowStepDefinition)
                .Include(r => r.StepInstances)
                    .ThenInclude(s => s.ApprovalDecision)
                .Include(r => r.Tasks)
                .FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken);

            if (request is null)
                return (false, "Request not found.");

            if (request.Status != RequestStatus.PendingApproval)
                return (false, $"Request is not awaiting approval (current status: {request.Status}).");

            var stepInstance = request.StepInstances.FirstOrDefault(s => s.Id == stepInstanceId);
            if (stepInstance is null)
                return (false, "Step instance not found.");

            if (request.CurrentStepInstanceId != stepInstance.Id)
                return (false, "This step is not the current active step.");

            if (stepInstance.Status != StepInstanceStatus.Pending)
                return (false, "This step has already been processed.");

            var stepDef = stepInstance.WorkflowStepDefinition;
            if (stepDef.StepType != StepType.Approval)
                return (false, "Current step is not an approval step.");

            var actingUser = await _userManager.FindByIdAsync(actingUserId);
            if (actingUser is null)
                return (false, "Acting user not found.");

            var isAdmin = await _userManager.IsInRoleAsync(actingUser, Roles.Administrator);
            var isAssignedUser = stepInstance.AssignedToUserId == actingUserId;

            var authorized = isAdmin || isAssignedUser;
            if (!authorized && stepInstance.AssignedToUserId is null && !string.IsNullOrWhiteSpace(stepDef.AssignedRole))
                authorized = await _userManager.IsInRoleAsync(actingUser, stepDef.AssignedRole);

            if (!authorized)
                return (false, "You are not authorized to act on this approval step.");

            if (stepDef.RequiresComment && string.IsNullOrWhiteSpace(comments))
                return (false, "A comment is required for this decision.");

            var previousRequestStatus = request.Status;

            _db.ApprovalDecisions.Add(new ApprovalDecision
            {
                WorkflowStepInstanceId = stepInstance.Id,
                DecidedByUserId = actingUserId,
                Decision = decision,
                Comments = comments?.Trim(),
                DecidedAtUtc = DateTime.UtcNow
            });

            if (decision == ApprovalDecisionType.Approved)
            {
                stepInstance.Status = StepInstanceStatus.Approved;
                stepInstance.CompletedAtUtc = DateTime.UtcNow;

                _db.WorkflowHistories.Add(new WorkflowHistory
                {
                    WorkflowRequestId = request.Id,
                    Action = "RequestApproved",
                    PreviousStatus = previousRequestStatus.ToString(),
                    NewStatus = previousRequestStatus.ToString(),
                    PerformedByUserId = actingUserId,
                    Comments = comments?.Trim(),
                    TimestampUtc = DateTime.UtcNow
                });

                await _notifications.CreateAsync(
                    request.RequesterId,
                    "Request approved",
                    $"Your request {request.RequestNumber} was approved at step '{stepDef.Name}'.",
                    request.Id,
                    $"/Requests/Details/{request.Id}");

                await AdvanceWorkflowAsync(request, stepInstance, actingUserId, cancellationToken);
            }
            else if (decision == ApprovalDecisionType.Rejected)
            {
                stepInstance.Status = StepInstanceStatus.Rejected;
                stepInstance.CompletedAtUtc = DateTime.UtcNow;

                request.Status = RequestStatus.Rejected;
                request.CompletedAtUtc = DateTime.UtcNow;
                request.LastUpdatedAtUtc = DateTime.UtcNow;

                foreach (var s in request.StepInstances.Where(s => s.Id != stepInstance.Id && s.Status == StepInstanceStatus.Pending))
                    s.Status = StepInstanceStatus.Cancelled;

                _db.WorkflowHistories.Add(new WorkflowHistory
                {
                    WorkflowRequestId = request.Id,
                    Action = "RequestRejected",
                    PreviousStatus = previousRequestStatus.ToString(),
                    NewStatus = RequestStatus.Rejected.ToString(),
                    PerformedByUserId = actingUserId,
                    Comments = comments?.Trim(),
                    TimestampUtc = DateTime.UtcNow
                });

                await _notifications.CreateAsync(
                    request.RequesterId,
                    "Request rejected",
                    $"Your request {request.RequestNumber} was rejected at step '{stepDef.Name}'.",
                    request.Id,
                    $"/Requests/Details/{request.Id}");
            }
            else if (decision == ApprovalDecisionType.ReturnedForRevision)
            {
                stepInstance.Status = StepInstanceStatus.Returned;

                request.Status = RequestStatus.ReturnedForRevision;
                request.LastUpdatedAtUtc = DateTime.UtcNow;

                _db.WorkflowHistories.Add(new WorkflowHistory
                {
                    WorkflowRequestId = request.Id,
                    Action = "RequestReturnedForRevision",
                    PreviousStatus = previousRequestStatus.ToString(),
                    NewStatus = RequestStatus.ReturnedForRevision.ToString(),
                    PerformedByUserId = actingUserId,
                    Comments = comments?.Trim(),
                    TimestampUtc = DateTime.UtcNow
                });

                await _notifications.CreateAsync(
                    request.RequesterId,
                    "Request returned for revision",
                    $"Your request {request.RequestNumber} was returned for revision at step '{stepDef.Name}'.",
                    request.Id,
                    $"/Requests/Revise/{request.Id}");
            }

            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _audit.LogAsync(
                nameof(WorkflowRequest),
                request.Id.ToString(),
                decision.ToString(),
                $"Request {request.RequestNumber}: {decision} at step '{stepDef.Name}' by {actingUserFullName}.",
                actingUserId);

            return (true, null);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Error processing approval for request {RequestId}", requestId);
            return (false, "An error occurred while processing the approval.");
        }
    }

    private async Task AdvanceWorkflowAsync(
        WorkflowRequest request,
        WorkflowStepInstance completedStep,
        string actingUserId,
        CancellationToken cancellationToken)
    {
        var version = await _db.WorkflowTemplateVersions
            .Include(v => v.Steps)
            .FirstOrDefaultAsync(v => v.Id == request.WorkflowTemplateVersionId, cancellationToken);

        if (version is null)
        {
            request.Status = RequestStatus.Completed;
            request.CompletedAtUtc = DateTime.UtcNow;
            request.LastUpdatedAtUtc = DateTime.UtcNow;
            return;
        }

        var currentOrder = completedStep.WorkflowStepDefinition.Order;

        var nextStep = version.Steps
            .Where(s => s.Order > currentOrder)
            .OrderBy(s => s.Order)
            .FirstOrDefault();

        if (nextStep is null)
        {
            request.Status = RequestStatus.Completed;
            request.CompletedAtUtc = DateTime.UtcNow;
            request.LastUpdatedAtUtc = DateTime.UtcNow;

            _db.WorkflowHistories.Add(new WorkflowHistory
            {
                WorkflowRequestId = request.Id,
                Action = "WorkflowCompleted",
                PreviousStatus = request.Status.ToString(),
                NewStatus = RequestStatus.Completed.ToString(),
                PerformedByUserId = actingUserId,
                Comments = "Workflow completed.",
                TimestampUtc = DateTime.UtcNow
            });

            await _notifications.CreateAsync(
                request.RequesterId,
                "Workflow completed",
                $"Your request {request.RequestNumber} has been completed.",
                request.Id,
                $"/Requests/Details/{request.Id}");

            return;
        }

        var nextInstance = new WorkflowStepInstance
        {
            WorkflowRequestId = request.Id,
            WorkflowStepDefinitionId = nextStep.Id,
            Status = StepInstanceStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow,
            DueAtUtc = nextStep.DueInDays.HasValue
                ? DateTime.UtcNow.AddDays(nextStep.DueInDays.Value)
                : null
        };

        if (nextStep.StepType == StepType.Approval)
            nextInstance.AssignedToUserId = await ResolveApproverAsync(nextStep, request.RequesterId, cancellationToken);

        request.StepInstances.Add(nextInstance);
        await _db.SaveChangesAsync(cancellationToken);

        request.CurrentStepInstanceId = nextInstance.Id;
        request.LastUpdatedAtUtc = DateTime.UtcNow;

        if (nextStep.StepType == StepType.Task)
        {
            var task = new WorkflowTask
            {
                WorkflowRequestId = request.Id,
                WorkflowStepInstanceId = nextInstance.Id,
                Title = $"{nextStep.Name} — {request.RequestNumber}",
                Description = nextStep.Instructions,
                AssignedToUserId = nextInstance.AssignedToUserId ?? nextStep.AssignedUserId,
                DepartmentId = request.DepartmentId,
                Priority = TaskPriority.Normal,
                Status = WorkflowAutomationSystem.Models.Enums.TaskStatus.Pending,
                CreatedAtUtc = DateTime.UtcNow,
                DueAtUtc = nextInstance.DueAtUtc
            };

            _db.WorkflowTasks.Add(task);
            request.Status = RequestStatus.InProgress;

            _db.WorkflowHistories.Add(new WorkflowHistory
            {
                WorkflowRequestId = request.Id,
                Action = "TaskAssigned",
                PreviousStatus = RequestStatus.PendingApproval.ToString(),
                NewStatus = RequestStatus.InProgress.ToString(),
                PerformedByUserId = actingUserId,
                Comments = $"Task '{task.Title}' created.",
                TimestampUtc = DateTime.UtcNow
            });

            if (task.AssignedToUserId is not null)
            {
                await _notifications.CreateAsync(
                    task.AssignedToUserId,
                    "New task assigned",
                    $"Task '{task.Title}' for request {request.RequestNumber} has been assigned to you.",
                    request.Id,
                    $"/Tasks/Details/{task.Id}");
            }
        }
        else if (nextStep.StepType == StepType.Completion)
        {
            nextInstance.Status = StepInstanceStatus.Completed;
            nextInstance.CompletedAtUtc = DateTime.UtcNow;

            request.Status = RequestStatus.Completed;
            request.CompletedAtUtc = DateTime.UtcNow;
            request.LastUpdatedAtUtc = DateTime.UtcNow;

            _db.WorkflowHistories.Add(new WorkflowHistory
            {
                WorkflowRequestId = request.Id,
                Action = "WorkflowCompleted",
                PreviousStatus = RequestStatus.PendingApproval.ToString(),
                NewStatus = RequestStatus.Completed.ToString(),
                PerformedByUserId = actingUserId,
                Comments = "Workflow completed.",
                TimestampUtc = DateTime.UtcNow
            });

            await _notifications.CreateAsync(
                request.RequesterId,
                "Workflow completed",
                $"Your request {request.RequestNumber} has been completed.",
                request.Id,
                $"/Requests/Details/{request.Id}");
        }
        else
        {
            _db.WorkflowHistories.Add(new WorkflowHistory
            {
                WorkflowRequestId = request.Id,
                Action = "ApprovalAssigned",
                PreviousStatus = RequestStatus.PendingApproval.ToString(),
                NewStatus = RequestStatus.PendingApproval.ToString(),
                PerformedByUserId = actingUserId,
                Comments = $"Next step '{nextStep.Name}' assigned.",
                TimestampUtc = DateTime.UtcNow
            });

            if (nextInstance.AssignedToUserId is not null)
            {
                await _notifications.CreateAsync(
                    nextInstance.AssignedToUserId,
                    "New approval assigned",
                    $"Request {request.RequestNumber} requires your approval at step '{nextStep.Name}'.",
                    request.Id,
                    $"/Requests/Details/{request.Id}");
            }
        }
    }

    private async Task<string?> ResolveApproverAsync(
        WorkflowStepDefinition step,
        string requesterId,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(step.AssignedUserId))
            return step.AssignedUserId;

        if (string.IsNullOrWhiteSpace(step.AssignedRole))
            return null;

        var requester = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == requesterId, cancellationToken);

        var usersInRole = await _userManager.GetUsersInRoleAsync(step.AssignedRole);
        var active = usersInRole.Where(u => u.IsActive).ToList();

        if (requester?.DepartmentId is not null)
        {
            var sameDept = active.FirstOrDefault(u => u.DepartmentId == requester.DepartmentId);
            if (sameDept is not null)
                return sameDept.Id;
        }

        return active.FirstOrDefault()?.Id;
    }

    public async Task<(bool Success, string? Error)> CancelWorkflowAsync(
        int requestId,
        string actingUserId,
        string actingUserName,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var request = await _db.WorkflowRequests
            .Include(r => r.StepInstances)
            .Include(r => r.Tasks)
            .FirstOrDefaultAsync(r => r.Id == requestId, cancellationToken);

        if (request is null)
            return (false, "Request not found.");

        if (!isAdmin && request.RequesterId != actingUserId)
            return (false, "You are not allowed to cancel this request.");

        if (request.Status != RequestStatus.PendingApproval &&
            request.Status != RequestStatus.ReturnedForRevision &&
            request.Status != RequestStatus.Draft)
            return (false, "Only pending, returned, or draft requests can be cancelled.");

        var previous = request.Status;
        request.Status = RequestStatus.Cancelled;
        request.LastUpdatedAtUtc = DateTime.UtcNow;

        foreach (var step in request.StepInstances.Where(s => s.Status == StepInstanceStatus.Pending))
            step.Status = StepInstanceStatus.Cancelled;

        foreach (var task in request.Tasks.Where(t =>
                     t.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Pending ||
                     t.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.InProgress))
        {
            task.Status = WorkflowAutomationSystem.Models.Enums.TaskStatus.Cancelled;
        }

        _db.WorkflowHistories.Add(new WorkflowHistory
        {
            WorkflowRequestId = request.Id,
            Action = "RequestCancelled",
            PreviousStatus = previous.ToString(),
            NewStatus = RequestStatus.Cancelled.ToString(),
            PerformedByUserId = actingUserId,
            Comments = $"Cancelled by {actingUserName}",
            TimestampUtc = DateTime.UtcNow
        });

        await _db.SaveChangesAsync(cancellationToken);

        await _audit.LogAsync(
            nameof(WorkflowRequest),
            request.Id.ToString(),
            "RequestCancelled",
            $"Request {request.RequestNumber} cancelled by {actingUserName}.",
            actingUserId);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> CompleteTaskAsync(
        int taskId,
        string actingUserId,
        string actingUserName,
        string? processingNotes,
        CancellationToken cancellationToken = default)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(
            System.Data.IsolationLevel.Serializable, cancellationToken);

        try
        {
            var task = await _db.WorkflowTasks
                .Include(t => t.WorkflowRequest)
                .Include(t => t.WorkflowStepInstance)
                    .ThenInclude(s => s!.WorkflowStepDefinition)
                .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

            if (task is null)
                return (false, "Task not found.");

            if (task.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Completed)
                return (false, "Task is already completed.");

            if (task.Status == WorkflowAutomationSystem.Models.Enums.TaskStatus.Cancelled)
                return (false, "Task is cancelled.");

            var actingUser = await _userManager.FindByIdAsync(actingUserId);
            if (actingUser is null)
                return (false, "Acting user not found.");

            var isAdmin = await _userManager.IsInRoleAsync(actingUser, Roles.Administrator);
            var isAssigned = task.AssignedToUserId == actingUserId;

            if (!isAdmin && !isAssigned)
                return (false, "You are not authorized to complete this task.");

            task.Status = WorkflowAutomationSystem.Models.Enums.TaskStatus.Completed;
            task.CompletedAtUtc = DateTime.UtcNow;
            task.ProcessingNotes = processingNotes?.Trim();

            var stepInstance = task.WorkflowStepInstance;
            if (stepInstance is not null)
            {
                stepInstance.Status = StepInstanceStatus.Completed;
                stepInstance.CompletedAtUtc = DateTime.UtcNow;
            }

            var request = task.WorkflowRequest;
            request.LastUpdatedAtUtc = DateTime.UtcNow;

            _db.WorkflowHistories.Add(new WorkflowHistory
            {
                WorkflowRequestId = request.Id,
                Action = "TaskCompleted",
                PreviousStatus = request.Status.ToString(),
                NewStatus = request.Status.ToString(),
                PerformedByUserId = actingUserId,
                Comments = $"Task '{task.Title}' completed by {actingUserName}.",
                TimestampUtc = DateTime.UtcNow
            });

            await _notifications.CreateAsync(
                request.RequesterId,
                "Task completed",
                $"Task '{task.Title}' for request {request.RequestNumber} has been completed.",
                request.Id,
                $"/Requests/Details/{request.Id}");

            if (stepInstance is not null)
                await AdvanceWorkflowAsync(request, stepInstance, actingUserId, cancellationToken);

            await _db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);

            await _audit.LogAsync(
                nameof(WorkflowTask),
                task.Id.ToString(),
                "TaskCompleted",
                $"Task '{task.Title}' completed by {actingUserName}.",
                actingUserId);

            return (true, null);
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "Error completing task {TaskId}", taskId);
            return (false, "An error occurred while completing the task.");
        }
    }
}