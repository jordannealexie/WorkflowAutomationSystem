using WorkflowAutomationSystem.ViewModels.Shared;
using WorkflowAutomationSystem.ViewModels.Users;

namespace WorkflowAutomationSystem.Interfaces;

public interface IUserService
{
    Task<PagedResult<UserListItemViewModel>> GetPagedAsync(UserListFilterViewModel filter, int page, int pageSize);
    Task<UserEditViewModel?> GetForEditAsync(string id);
    Task<(bool Success, string? Error)> UpdateAsync(UserEditViewModel model, string? performedByUserId);
    Task<(bool Success, string? Error)> ToggleActiveAsync(string id, string? performedByUserId);
    Task<(bool Success, string? Error)> SendPasswordResetLinkAsync(string id, string? performedByUserId, Func<string, string, string> buildResetUrl);
    Task<List<string>> GetRoleNamesAsync();
}