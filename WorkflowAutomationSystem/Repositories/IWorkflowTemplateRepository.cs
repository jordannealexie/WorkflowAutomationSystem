using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.Shared;
using WorkflowAutomationSystem.ViewModels.Templates;

namespace WorkflowAutomationSystem.Repositories;

public interface IWorkflowTemplateRepository
{
    Task<PagedResult<WorkflowTemplateListItemViewModel>> GetPagedAsync(
        string? search, string? category, int? departmentId, bool? isActive,
        int page, int pageSize);

    Task<WorkflowTemplate?> GetWithVersionsAndStepsAsync(int templateId);

    Task<WorkflowTemplateVersion?> GetCurrentVersionWithStepsAsync(int templateId);

    Task<WorkflowTemplate?> GetByIdAsync(int templateId);

    Task<List<string>> GetDistinctCategoriesAsync();

    Task<List<WorkflowTemplateVersion>> GetVersionsAsync(int templateId);
}