using Microsoft.AspNetCore.Identity;

namespace WorkflowAutomationSystem.Models;

/// <summary>
/// Extends ASP.NET Core Identity user with department and profile fields.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string? JobTitle { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public ICollection<WorkflowRequest> Requests { get; set; } = new List<WorkflowRequest>();
    public ICollection<WorkflowTask> AssignedTasks { get; set; } = new List<WorkflowTask>();
    public ICollection<ApprovalDecision> ApprovalDecisions { get; set; } = new List<ApprovalDecision>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}