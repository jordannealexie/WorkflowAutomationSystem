using WorkflowAutomationSystem.ViewModels.Shared;
using WorkflowAutomationSystem.ViewModels.Templates;

namespace WorkflowAutomationSystem.Interfaces;

public interface IWorkflowTemplateService
{
    Task<PagedResult<WorkflowTemplateListItemViewModel>> GetPagedAsync(
        string? search, string? category, int? departmentId, bool? isActive,
        int page, int pageSize);

    Task<WorkflowTemplateDetailsViewModel?> GetDetailsAsync(int templateId);

    Task<WorkflowTemplateFormViewModel?> GetForEditAsync(int templateId);

    Task<(bool Success, string? Error, int TemplateId)> CreateAsync(
        WorkflowTemplateFormViewModel model, string? performedByUserId);

    Task<(bool Success, string? Error)> UpdateTemplateAsync(
        WorkflowTemplateFormViewModel model, bool createNewVersion, string? performedByUserId);

    Task<(bool Success, string? Error)> ToggleActiveAsync(int templateId, string? performedByUserId);

    Task<List<string>> GetCategoriesAsync();
}