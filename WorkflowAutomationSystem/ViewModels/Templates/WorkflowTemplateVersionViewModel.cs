namespace WorkflowAutomationSystem.ViewModels.Templates;

public class WorkflowTemplateVersionViewModel
{
    public int Id { get; set; }
    public int VersionNumber { get; set; }
    public bool IsCurrent { get; set; }
    public bool IsPublished { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public List<WorkflowTemplateStepViewModel> Steps { get; set; } = new();
}

public class WorkflowTemplateStepViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Order { get; set; }
    public string StepType { get; set; } = string.Empty;
    public string? AssignedRole { get; set; }
    public string? AssignedUserName { get; set; }
    public string? Instructions { get; set; }
    public int? DueInDays { get; set; }
    public bool RequiresComment { get; set; }
}