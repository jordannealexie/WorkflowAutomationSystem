using WorkflowAutomationSystem.Models.Enums;
using WorkflowAutomationSystem.ViewModels.Steps;

namespace WorkflowAutomationSystem.Interfaces;

public interface IWorkflowStepService
{
    Task<StepListViewModel?> GetStepsForTemplateAsync(int templateId);

    Task<StepFormViewModel?> GetForCreateAsync(int templateId);

    Task<(bool Success, string? Error)> CreateAsync(StepFormViewModel model, string? performedByUserId);

    Task<StepFormViewModel?> GetForEditAsync(int stepId);

    Task<(bool Success, string? Error)> UpdateAsync(StepFormViewModel model, string? performedByUserId);

    Task<(bool Success, string? Error)> DeleteAsync(int stepId, string? performedByUserId);

    Task<(bool Success, string? Error)> MoveAsync(int stepId, bool moveUp, string? performedByUserId);

    Task<(bool Success, string? Error)> PublishCurrentVersionAsync(int templateId, string? performedByUserId);

    Task<(bool Success, string? Error)> CreateNewVersionAsync(int templateId, string? performedByUserId);
}