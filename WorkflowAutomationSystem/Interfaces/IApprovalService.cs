using WorkflowAutomationSystem.ViewModels.Approvals;
using WorkflowAutomationSystem.ViewModels.Shared;

namespace WorkflowAutomationSystem.Interfaces;

public interface IApprovalService
{
    Task<List<PendingApprovalListItemViewModel>> GetPendingForUserAsync(string userId, bool isAdmin);

    Task<PagedResult<ProcessedApprovalListItemViewModel>> GetProcessedForUserAsync(
        string userId, int page, int pageSize);

    Task<PendingApprovalListItemViewModel?> GetPendingStepAsync(int requestId, int stepInstanceId);

    Task<bool> IsUserApproverForStepAsync(int stepInstanceId, string userId, bool isAdmin);
}