using WorkflowAutomationSystem.Models.Enums;

namespace WorkflowAutomationSystem.Models;

public class WorkflowStepDefinition
{
    public int Id { get; set; }
    public int WorkflowTemplateVersionId { get; set; }
    public WorkflowTemplateVersion WorkflowTemplateVersion { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public int Order { get; set; }
    public StepType StepType { get; set; } = StepType.Approval;
    public string? AssignedRole { get; set; }
    public string? AssignedUserId { get; set; }
    public ApplicationUser? AssignedUser { get; set; }
    public string? Instructions { get; set; }
    public int? DueInDays { get; set; }
    public bool RequiresComment { get; set; }
}