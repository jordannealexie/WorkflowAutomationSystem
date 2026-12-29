using WorkflowAutomationSystem.ViewModels.Departments;
using WorkflowAutomationSystem.ViewModels.Shared;

namespace WorkflowAutomationSystem.Interfaces;

public interface IDepartmentService
{
    Task<PagedResult<DepartmentListItemViewModel>> GetPagedAsync(string? search, int page, int pageSize);
    Task<List<DepartmentListItemViewModel>> GetAllAsync();
    Task<DepartmentFormViewModel?> GetForEditAsync(int id);
    Task<(bool Success, string? Error, int Id)> CreateAsync(DepartmentFormViewModel model, string? performedByUserId);
    Task<(bool Success, string? Error)> UpdateAsync(DepartmentFormViewModel model, string? performedByUserId);
    Task<(bool Success, string? Error)> ToggleActiveAsync(int id, string? performedByUserId);
}