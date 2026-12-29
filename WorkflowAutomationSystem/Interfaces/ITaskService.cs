using WorkflowAutomationSystem.ViewModels.Shared;
using WorkflowAutomationSystem.ViewModels.Tasks;

namespace WorkflowAutomationSystem.Interfaces;

public interface ITaskService
{
    Task<PagedResult<TaskListItemViewModel>> GetPagedForUserAsync(
        string userId, bool isAdmin, string? search, string? status, int page, int pageSize);

    Task<TaskDetailsViewModel?> GetDetailsAsync(int taskId, string userId, bool isAdmin);

    Task<(bool Success, string? Error)> StartAsync(int taskId, string userId, string userName, bool isAdmin);

    Task<(bool Success, string? Error)> UpdateNotesAsync(int taskId, string? notes, string userId, bool isAdmin);

    Task<(bool Success, string? Error)> CompleteAsync(
        int taskId, string? processingNotes, string userId, string userName, bool isAdmin);
}
