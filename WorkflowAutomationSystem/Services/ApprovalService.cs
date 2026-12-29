using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models.Enums;
using WorkflowAutomationSystem.ViewModels.Approvals;
using WorkflowAutomationSystem.ViewModels.Shared;

namespace WorkflowAutomationSystem.Services;

public class ApprovalService : IApprovalService
{
    private readonly ApplicationDbContext _db;

    public ApprovalService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<PendingApprovalListItemViewModel>> GetPendingForUserAsync(string userId, bool isAdmin)
    {
        var query = _db.WorkflowStepInstances
            .Include(s => s.WorkflowRequest)
                .ThenInclude(r => r.Requester)
            .Include(s => s.WorkflowRequest)
                .ThenInclude(r => r.Department)
            .Include(s => s.WorkflowRequest)
                .ThenInclude(r => r.WorkflowTemplateVersion)
                    .ThenInclude(v => v.WorkflowTemplate)
            .Include(s => s.WorkflowStepDefinition)
            .AsNoTracking()
            .Where(s => s.Status == StepInstanceStatus.Pending
                        && s.WorkflowRequest.Status == RequestStatus.PendingApproval
                        && s.WorkflowRequest.CurrentStepInstanceId == s.Id
                        && s.WorkflowStepDefinition.StepType == StepType.Approval);

        if (!isAdmin)
            query = query.Where(s => s.AssignedToUserId == userId);

        return await query
            .OrderBy(s => s.CreatedAtUtc)
            .Select(s => new PendingApprovalListItemViewModel
            {
                RequestId = s.WorkflowRequestId,
                RequestNumber = s.WorkflowRequest.RequestNumber,
                Title = s.WorkflowRequest.Title,
                TemplateName = s.WorkflowRequest.WorkflowTemplateVersion.WorkflowTemplate.Name,
                RequesterName = s.WorkflowRequest.Requester.FullName,
                DepartmentName = s.WorkflowRequest.Department != null ? s.WorkflowRequest.Department.Name : null,
                StepInstanceId = s.Id,
                StepName = s.WorkflowStepDefinition.Name,
                StepOrder = s.WorkflowStepDefinition.Order,
                RequiresComment = s.WorkflowStepDefinition.RequiresComment,
                Instructions = s.WorkflowStepDefinition.Instructions,
                SubmittedAtUtc = s.WorkflowRequest.SubmittedAtUtc,
                DueAtUtc = s.DueAtUtc
            })
            .ToListAsync();
    }

    public async Task<PagedResult<ProcessedApprovalListItemViewModel>> GetProcessedForUserAsync(
        string userId, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.ApprovalDecisions
            .Include(d => d.WorkflowStepInstance)
                .ThenInclude(s => s.WorkflowStepDefinition)
            .Include(d => d.WorkflowStepInstance)
                .ThenInclude(s => s.WorkflowRequest)
            .AsNoTracking()
            .Where(d => d.DecidedByUserId == userId);

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(d => d.DecidedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new ProcessedApprovalListItemViewModel
            {
                DecisionId = d.Id,
                RequestId = d.WorkflowStepInstance.WorkflowRequestId,
                RequestNumber = d.WorkflowStepInstance.WorkflowRequest.RequestNumber,
                RequestTitle = d.WorkflowStepInstance.WorkflowRequest.Title,
                StepName = d.WorkflowStepInstance.WorkflowStepDefinition.Name,
                Decision = d.Decision.ToString(),
                Comments = d.Comments,
                DecidedAtUtc = d.DecidedAtUtc
            })
            .ToListAsync();

        return PagedResult<ProcessedApprovalListItemViewModel>.Create(items, total, page, pageSize);
    }

    public async Task<PendingApprovalListItemViewModel?> GetPendingStepAsync(int requestId, int stepInstanceId)
    {
        var step = await _db.WorkflowStepInstances
            .Include(s => s.WorkflowRequest)
                .ThenInclude(r => r.Requester)
            .Include(s => s.WorkflowRequest)
                .ThenInclude(r => r.Department)
            .Include(s => s.WorkflowRequest)
                .ThenInclude(r => r.WorkflowTemplateVersion)
                    .ThenInclude(v => v.WorkflowTemplate)
            .Include(s => s.WorkflowStepDefinition)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == stepInstanceId && s.WorkflowRequestId == requestId);

        if (step is null)
            return null;

        return new PendingApprovalListItemViewModel
        {
            RequestId = step.WorkflowRequestId,
            RequestNumber = step.WorkflowRequest.RequestNumber,
            Title = step.WorkflowRequest.Title,
            TemplateName = step.WorkflowRequest.WorkflowTemplateVersion.WorkflowTemplate.Name,
            RequesterName = step.WorkflowRequest.Requester.FullName,
            DepartmentName = step.WorkflowRequest.Department?.Name,
            StepInstanceId = step.Id,
            StepName = step.WorkflowStepDefinition.Name,
            StepOrder = step.WorkflowStepDefinition.Order,
            RequiresComment = step.WorkflowStepDefinition.RequiresComment,
            Instructions = step.WorkflowStepDefinition.Instructions,
            SubmittedAtUtc = step.WorkflowRequest.SubmittedAtUtc,
            DueAtUtc = step.DueAtUtc
        };
    }

    public async Task<bool> IsUserApproverForStepAsync(int stepInstanceId, string userId, bool isAdmin)
    {
        if (isAdmin)
            return true;

        var step = await _db.WorkflowStepInstances
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == stepInstanceId);

        if (step is null)
            return false;

        return step.AssignedToUserId == userId;
    }
}