namespace WorkflowAutomationSystem.ViewModels.Departments;

public class DepartmentListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int UserCount { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}