namespace WorkflowAutomationSystem.Models;

public class WorkflowTemplateVersion
{
    public int Id { get; set; }
    public int WorkflowTemplateId { get; set; }
    public WorkflowTemplate WorkflowTemplate { get; set; } = null!;
    public int VersionNumber { get; set; } = 1;
    public bool IsCurrent { get; set; } = true;
    public bool IsPublished { get; set; } = false;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<WorkflowStepDefinition> Steps { get; set; } = new List<WorkflowStepDefinition>();
    public ICollection<WorkflowRequest> Requests { get; set; } = new List<WorkflowRequest>();
}