using WorkflowAutomationSystem.ViewModels.AuditLogs;
using WorkflowAutomationSystem.ViewModels.Shared;

namespace WorkflowAutomationSystem.Interfaces;

public interface IAuditService
{
    Task LogAsync(
        string entityName,
        string entityId,
        string action,
        string? details = null,
        string? performedByUserId = null);

    Task<PagedResult<AuditLogListItemViewModel>> GetPagedAsync(
        AuditLogFilterViewModel filter, int page, int pageSize);

    Task<AuditLogDetailsViewModel?> GetByIdAsync(int id);

    Task<List<string>> GetDistinctEntityNamesAsync();

    Task<List<string>> GetDistinctActionsAsync();
}
