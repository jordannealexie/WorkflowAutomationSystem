namespace WorkflowAutomationSystem.ViewModels.Steps;

public class WorkflowStepDefinitionViewModel
{
    public int Id { get; set; }
    public int WorkflowTemplateVersionId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Order { get; set; }
    public string StepType { get; set; } = string.Empty;
    public string? AssignedRole { get; set; }
    public string? AssignedUserId { get; set; }
    public string? AssignedUserName { get; set; }
    public string? Instructions { get; set; }
    public int? DueInDays { get; set; }
    public bool RequiresComment { get; set; }
}