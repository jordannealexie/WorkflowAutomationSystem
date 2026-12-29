namespace WorkflowAutomationSystem.Models;

public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<ApplicationUser> Users { get; set; } = new List<ApplicationUser>();
    public ICollection<WorkflowTemplate> Templates { get; set; } = new List<WorkflowTemplate>();
    public ICollection<WorkflowRequest> Requests { get; set; } = new List<WorkflowRequest>();
    public ICollection<WorkflowTask> Tasks { get; set; } = new List<WorkflowTask>();
}