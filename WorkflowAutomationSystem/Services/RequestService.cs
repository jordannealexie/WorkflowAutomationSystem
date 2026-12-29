using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.Models.Enums;
using WorkflowAutomationSystem.ViewModels.Requests;
using WorkflowAutomationSystem.ViewModels.Shared;

namespace WorkflowAutomationSystem.Services;

public class RequestService : IRequestService
{
    private readonly ApplicationDbContext _db;
    private readonly IFileStorageService _fileStorage;
    private readonly IAuditService _audit;
    private readonly IWorkflowEngineService _engine;
    private readonly UserManager<ApplicationUser> _userManager;

    public RequestService(
        ApplicationDbContext db,
        IFileStorageService fileStorage,
        IAuditService audit,
        IWorkflowEngineService engine,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _fileStorage = fileStorage;
        _audit = audit;
        _engine = engine;
        _userManager = userManager;
    }

    public async Task<List<(int VersionId, string DisplayName)>> GetAvailableTemplatesAsync()
    {
        var templates = await _db.WorkflowTemplates
            .Include(t => t.Versions)
                .ThenInclude(v => v.Steps)
            .AsNoTracking()
            .Where(t => t.IsActive)
            .OrderBy(t => t.Name)
            .ToListAsync();

        var result = new List<(int VersionId, string DisplayName)>();

        foreach (var t in templates)
        {
            var current = t.Versions
                .Where(v => v.IsCurrent)
                .OrderByDescending(v => v.VersionNumber)
                .FirstOrDefault();

            if (current is not null && current.IsPublished && current.Steps.Any())
            {
                result.Add((current.Id, $"{t.Name} (v{current.VersionNumber})"));
            }
        }

        return result;
    }

    public async Task<(bool Success, string? Error, int RequestId)> CreateAsync(
        RequestCreateViewModel model, string requesterId, string requesterFullName)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            var version = await _db.WorkflowTemplateVersions
                .Include(v => v.WorkflowTemplate)
                .Include(v => v.Steps)
                .FirstOrDefaultAsync(v => v.Id == model.WorkflowTemplateVersionId);

            if (version is null || !version.IsCurrent || !version.IsPublished || !version.Steps.Any())
                return (false, "Selected workflow template is not available for submission.", 0);

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == requesterId);
            if (user is null)
                return (false, "Requester account not found.", 0);

            var requestNumber = await GenerateRequestNumberAsync();

            var request = new WorkflowRequest
            {
                RequestNumber = requestNumber,
                Title = model.Title.Trim(),
                Description = model.Description?.Trim(),
                WorkflowTemplateVersionId = version.Id,
                RequesterId = requesterId,
                DepartmentId = user.DepartmentId,
                Status = RequestStatus.PendingApproval,
                SubmittedAtUtc = DateTime.UtcNow,
                LastUpdatedAtUtc = DateTime.UtcNow
            };

            _db.WorkflowRequests.Add(request);
            await _db.SaveChangesAsync();

            // Delegate first step creation + approver resolution + notifications to the engine.
            await _engine.StartWorkflowAsync(request, version);

            if (model.Attachments != null && model.Attachments.Count > 0)
            {
                foreach (var file in model.Attachments)
                {
                    if (file.Length == 0) continue;

                    var (storedName, size, contentType) = await _fileStorage.SaveAsync(file);

                    _db.RequestAttachments.Add(new RequestAttachment
                    {
                        WorkflowRequestId = request.Id,
                        OriginalFileName = Path.GetFileName(file.FileName),
                        StoredFileName = storedName,
                        FileSizeBytes = size,
                        ContentType = contentType,
                        UploadedByUserId = requesterId,
                        UploadedAtUtc = DateTime.UtcNow
                    });
                }
            }

            _db.WorkflowHistories.Add(new WorkflowHistory
            {
                WorkflowRequestId = request.Id,
                Action = "RequestSubmitted",
                PreviousStatus = RequestStatus.Draft.ToString(),
                NewStatus = RequestStatus.PendingApproval.ToString(),
                PerformedByUserId = requesterId,
                Comments = $"Submitted by {requesterFullName}",
                TimestampUtc = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            await _audit.LogAsync(
                nameof(WorkflowRequest),
                request.Id.ToString(),
                "RequestSubmitted",
                $"Request {request.RequestNumber} submitted by {requesterFullName}.",
                requesterId);

            return (true, null, request.Id);
        }
        catch (InvalidOperationException ex)
        {
            await transaction.RollbackAsync();
            return (false, ex.Message, 0);
        }
        catch (Exception)
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    private async Task<string> GenerateRequestNumberAsync()
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"REQ-{year}-";

        await using var seqTx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

        var lastNumber = await _db.WorkflowRequests
            .Where(r => r.RequestNumber.StartsWith(prefix))
            .OrderByDescending(r => r.RequestNumber)
            .Select(r => r.RequestNumber)
            .FirstOrDefaultAsync();

        var nextSeq = 1;
        if (!string.IsNullOrEmpty(lastNumber))
        {
            var suffix = lastNumber.Substring(prefix.Length);
            if (int.TryParse(suffix, out var lastSeq))
                nextSeq = lastSeq + 1;
        }

        await seqTx.CommitAsync();
        return $"{prefix}{nextSeq:D6}";
    }

    public async Task<PagedResult<RequestListViewModel>> GetPagedForUserAsync(
        string userId, bool isAdmin, string? search, string? status, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.WorkflowRequests
            .Include(r => r.WorkflowTemplateVersion)
                .ThenInclude(v => v.WorkflowTemplate)
            .Include(r => r.Department)
            .Include(r => r.Requester)
            .AsNoTracking()
            .AsQueryable();

        if (!isAdmin)
            query = query.Where(r =>
                r.RequesterId == userId ||
                r.StepInstances.Any(s => s.AssignedToUserId == userId) ||
                r.Tasks.Any(t => t.AssignedToUserId == userId));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r => r.RequestNumber.Contains(term) || r.Title.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<RequestStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(r => r.Status == parsedStatus);
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(r => r.SubmittedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RequestListViewModel
            {
                Id = r.Id,
                RequestNumber = r.RequestNumber,
                Title = r.Title,
                TemplateName = r.WorkflowTemplateVersion.WorkflowTemplate.Name,
                DepartmentName = r.Department != null ? r.Department.Name : null,
                Status = r.Status.ToString(),
                RequesterName = r.Requester.FullName,
                SubmittedAtUtc = r.SubmittedAtUtc,
                DueAtUtc = r.DueAtUtc,
                CompletedAtUtc = r.CompletedAtUtc,
                CanCancel = (r.Status == RequestStatus.PendingApproval
                             || r.Status == RequestStatus.ReturnedForRevision
                             || r.Status == RequestStatus.Draft),
                CanRevise = r.Status == RequestStatus.ReturnedForRevision
            })
            .ToListAsync();

        return PagedResult<RequestListViewModel>.Create(items, total, page, pageSize);
    }

    public async Task<RequestDetailsViewModel?> GetDetailsAsync(int requestId, string userId, bool isAdmin)
    {
        var request = await _db.WorkflowRequests
            .Include(r => r.WorkflowTemplateVersion)
                .ThenInclude(v => v.WorkflowTemplate)
            .Include(r => r.Department)
            .Include(r => r.Requester)
            .Include(r => r.StepInstances)
                .ThenInclude(s => s.WorkflowStepDefinition)
            .Include(r => r.StepInstances)
                .ThenInclude(s => s.AssignedToUser)
            .Include(r => r.StepInstances)
                .ThenInclude(s => s.ApprovalDecision)
            .Include(r => r.Attachments)
                .ThenInclude(a => a.UploadedByUser)
            .Include(r => r.History)
                .ThenInclude(h => h.PerformedByUser)
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == requestId);

        if (request is null)
            return null;

        // Resource-level auth: admin, requester, assigned approver on any step, or assigned task user.
        var user = await _userManager.FindByIdAsync(userId);
        var isManagerOrAdmin = user is not null &&
            (await _userManager.IsInRoleAsync(user, Roles.Manager) ||
             await _userManager.IsInRoleAsync(user, Roles.Administrator));
        var isAssignedApprover = request.StepInstances.Any(s => s.AssignedToUserId == userId);
        var isAssignedTaskUser = await _db.WorkflowTasks.AnyAsync(t => t.WorkflowRequestId == requestId && t.AssignedToUserId == userId);

        if (!isAdmin && request.RequesterId != userId && !isAssignedApprover && !isAssignedTaskUser && !isManagerOrAdmin)
            return null;

        var currentStepInstance = request.CurrentStepInstanceId.HasValue
            ? request.StepInstances.FirstOrDefault(s => s.Id == request.CurrentStepInstanceId)
            : null;

        var canApprove = currentStepInstance is not null
                         && currentStepInstance.Status == StepInstanceStatus.Pending
                         && currentStepInstance.WorkflowStepDefinition.StepType == StepType.Approval
                         && (isAdmin || currentStepInstance.AssignedToUserId == userId
                             || (currentStepInstance.AssignedToUserId is null &&
                                 !string.IsNullOrWhiteSpace(currentStepInstance.WorkflowStepDefinition.AssignedRole) &&
                                 user is not null &&
                                 await _userManager.IsInRoleAsync(user, currentStepInstance.WorkflowStepDefinition.AssignedRole)));

        return new RequestDetailsViewModel
        {
            Id = request.Id,
            RequestNumber = request.RequestNumber,
            Title = request.Title,
            Description = request.Description,
            TemplateName = request.WorkflowTemplateVersion.WorkflowTemplate.Name,
            TemplateVersionNumber = request.WorkflowTemplateVersion.VersionNumber,
            DepartmentName = request.Department?.Name,
            RequesterName = request.Requester.FullName,
            RequesterEmail = request.Requester.Email ?? string.Empty,
            Status = request.Status.ToString(),
            CurrentStepName = currentStepInstance?.WorkflowStepDefinition?.Name,
            SubmittedAtUtc = request.SubmittedAtUtc,
            LastUpdatedAtUtc = request.LastUpdatedAtUtc,
            CompletedAtUtc = request.CompletedAtUtc,
            DueAtUtc = request.DueAtUtc,
            CanCancel = (request.Status == RequestStatus.PendingApproval
                         || request.Status == RequestStatus.ReturnedForRevision
                         || request.Status == RequestStatus.Draft)
                        && (isAdmin || request.RequesterId == userId),
            CanRevise = request.Status == RequestStatus.ReturnedForRevision && request.RequesterId == userId,
            CurrentStepInstanceId = currentStepInstance?.Id,
            CurrentStepType = currentStepInstance?.WorkflowStepDefinition.StepType.ToString(),
            CurrentStepRequiresComment = currentStepInstance?.WorkflowStepDefinition.RequiresComment ?? false,
            CurrentStepInstructions = currentStepInstance?.WorkflowStepDefinition.Instructions,
            CanApprove = canApprove,
            Steps = request.StepInstances
                .OrderBy(s => s.WorkflowStepDefinition.Order)
                .Select(s => new RequestStepTimelineItemViewModel
                {
                    StepInstanceId = s.Id,
                    Order = s.WorkflowStepDefinition.Order,
                    StepName = s.WorkflowStepDefinition.Name,
                    StepType = s.WorkflowStepDefinition.StepType.ToString(),
                    Status = s.Status.ToString(),
                    AssignedToName = s.AssignedToUser?.FullName,
                    CreatedAtUtc = s.CreatedAtUtc,
                    DueAtUtc = s.DueAtUtc,
                    CompletedAtUtc = s.CompletedAtUtc,
                    DecisionComments = s.ApprovalDecision?.Comments
                })
                .ToList(),
            Attachments = request.Attachments
                .OrderByDescending(a => a.UploadedAtUtc)
                .Select(a => new RequestAttachmentViewModel
                {
                    Id = a.Id,
                    OriginalFileName = a.OriginalFileName,
                    FileSizeBytes = a.FileSizeBytes,
                    UploadedAtUtc = a.UploadedAtUtc,
                    UploadedByName = a.UploadedByUser.FullName
                })
                .ToList(),
            History = request.History
                .OrderBy(h => h.TimestampUtc)
                .Select(h => new RequestHistoryViewModel
                {
                    Action = h.Action,
                    PreviousStatus = h.PreviousStatus,
                    NewStatus = h.NewStatus,
                    PerformedByName = h.PerformedByUser?.FullName,
                    Comments = h.Comments,
                    TimestampUtc = h.TimestampUtc
                })
                .ToList()
        };
    }

    public async Task<(bool Success, string? Error)> CancelAsync(
        int requestId, string userId, bool isAdmin, string? performedByName)
    {
        return await _engine.CancelWorkflowAsync(requestId, userId, performedByName ?? string.Empty, isAdmin);
    }

    public async Task<RequestReviseViewModel?> GetForReviseAsync(int requestId, string userId)
    {
        var request = await _db.WorkflowRequests
            .Include(r => r.WorkflowTemplateVersion)
                .ThenInclude(v => v.WorkflowTemplate)
            .Include(r => r.Attachments)
            .FirstOrDefaultAsync(r => r.Id == requestId);

        if (request is null) return null;
        if (request.RequesterId != userId || request.Status != RequestStatus.ReturnedForRevision) return null;

        var returnComment = await _db.WorkflowHistories
            .Where(h => h.WorkflowRequestId == requestId && h.Action == "RequestReturnedForRevision")
            .OrderByDescending(h => h.TimestampUtc)
            .Select(h => h.Comments)
            .FirstOrDefaultAsync();

        return new RequestReviseViewModel
        {
            Id = request.Id,
            RequestNumber = request.RequestNumber,
            TemplateName = request.WorkflowTemplateVersion.WorkflowTemplate.Name,
            ReturnedComments = returnComment,
            Title = request.Title,
            Description = request.Description,
            ExistingAttachments = request.Attachments
                .OrderByDescending(a => a.UploadedAtUtc)
                .Select(a => new RequestAttachmentViewModel
                {
                    Id = a.Id,
                    OriginalFileName = a.OriginalFileName,
                    FileSizeBytes = a.FileSizeBytes,
                    UploadedAtUtc = a.UploadedAtUtc
                })
                .ToList()
        };
    }

    public async Task<(bool Success, string? Error)> ReviseAsync(RequestReviseViewModel model, string userId, string userName)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var request = await _db.WorkflowRequests
                .Include(r => r.StepInstances)
                    .ThenInclude(s => s.WorkflowStepDefinition)
                .FirstOrDefaultAsync(r => r.Id == model.Id);

            if (request is null) return (false, "Request not found.");
            if (request.RequesterId != userId) return (false, "You are not allowed to revise this request.");
            if (request.Status != RequestStatus.ReturnedForRevision) return (false, "Only requests returned for revision can be revised.");

            request.Title = model.Title.Trim();
            request.Description = model.Description?.Trim();
            request.Status = RequestStatus.PendingApproval;
            request.LastUpdatedAtUtc = DateTime.UtcNow;

            var returnedStep = request.StepInstances
                .OrderByDescending(s => s.CreatedAtUtc)
                .FirstOrDefault(s => s.Status == StepInstanceStatus.Returned);

            if (returnedStep is not null)
            {
                returnedStep.Status = StepInstanceStatus.Pending;
                request.CurrentStepInstanceId = returnedStep.Id;
            }

            if (model.Attachments is { Count: > 0 })
            {
                foreach (var file in model.Attachments)
                {
                    if (file.Length == 0) continue;
                    var (storedName, size, contentType) = await _fileStorage.SaveAsync(file);

                    _db.RequestAttachments.Add(new RequestAttachment
                    {
                        WorkflowRequestId = request.Id,
                        OriginalFileName = Path.GetFileName(file.FileName),
                        StoredFileName = storedName,
                        FileSizeBytes = size,
                        ContentType = contentType,
                        UploadedByUserId = userId,
                        UploadedAtUtc = DateTime.UtcNow
                    });
                }
            }

            _db.WorkflowHistories.Add(new WorkflowHistory
            {
                WorkflowRequestId = request.Id,
                Action = "RequestResubmitted",
                PreviousStatus = RequestStatus.ReturnedForRevision.ToString(),
                NewStatus = RequestStatus.PendingApproval.ToString(),
                PerformedByUserId = userId,
                Comments = $"Revised and resubmitted by {userName}",
                TimestampUtc = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            await _audit.LogAsync(
                nameof(WorkflowRequest),
                request.Id.ToString(),
                "RequestResubmitted",
                $"Request {request.RequestNumber} revised by {userName}.",
                userId);

            return (true, null);
        }
        catch (InvalidOperationException ex)
        {
            await tx.RollbackAsync();
            return (false, ex.Message);
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task<(bool Success, string? Error)> AddAttachmentsAsync(
        int requestId, List<IFormFile> files, string userId, string userName)
    {
        var request = await _db.WorkflowRequests.FirstOrDefaultAsync(r => r.Id == requestId);
        if (request is null) return (false, "Request not found.");
        if (request.RequesterId != userId) return (false, "Only the requester can add attachments.");
        if (files is null || files.Count == 0) return (false, "No files selected.");

        try
        {
            foreach (var file in files)
            {
                if (file.Length == 0) continue;
                var (storedName, size, contentType) = await _fileStorage.SaveAsync(file);

                _db.RequestAttachments.Add(new RequestAttachment
                {
                    WorkflowRequestId = request.Id,
                    OriginalFileName = Path.GetFileName(file.FileName),
                    StoredFileName = storedName,
                    FileSizeBytes = size,
                    ContentType = contentType,
                    UploadedByUserId = userId,
                    UploadedAtUtc = DateTime.UtcNow
                });
            }

            request.LastUpdatedAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            await _audit.LogAsync(
                nameof(WorkflowRequest),
                request.Id.ToString(),
                "AttachmentAdded",
                $"Attachments added to request {request.RequestNumber} by {userName}.",
                userId);

            return (true, null);
        }
        catch (InvalidOperationException ex)
        {
            return (false, ex.Message);
        }
    }

    public async Task<RequestAttachment?> GetAttachmentForDownloadAsync(int attachmentId, string userId, bool isAdmin)
    {
        var attachment = await _db.RequestAttachments
            .Include(a => a.WorkflowRequest)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == attachmentId);

        if (attachment is null) return null;

        var user = await _userManager.FindByIdAsync(userId);
        var isManagerOrAdmin = user is not null &&
            (await _userManager.IsInRoleAsync(user, Roles.Manager) ||
             await _userManager.IsInRoleAsync(user, Roles.Administrator));
        var isAssigned = await _db.WorkflowStepInstances.AnyAsync(s =>
            s.WorkflowRequestId == attachment.WorkflowRequestId && s.AssignedToUserId == userId);

        if (!isAdmin && attachment.WorkflowRequest.RequesterId != userId && !isAssigned && !isManagerOrAdmin)
            return null;

        return attachment;
    }
}