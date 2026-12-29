namespace WorkflowAutomationSystem.ViewModels.Templates;

public class WorkflowTemplateDetailsViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Category { get; set; }
    public string? DepartmentName { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public List<WorkflowTemplateVersionViewModel> Versions { get; set; } = new();
}