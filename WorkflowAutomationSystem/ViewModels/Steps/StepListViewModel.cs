namespace WorkflowAutomationSystem.ViewModels.Steps;

public class StepListViewModel
{
    public int TemplateId { get; set; }
    public string TemplateName { get; set; } = string.Empty;
    public int VersionId { get; set; }
    public int VersionNumber { get; set; }
    public bool IsPublished { get; set; }
    public bool IsCurrent { get; set; }
    public bool HasPinnedRequests { get; set; }
    public bool CanEditStructure => !HasPinnedRequests;

    public List<WorkflowStepDefinitionViewModel> Steps { get; set; } = new();
}