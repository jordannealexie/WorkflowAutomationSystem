namespace WorkflowAutomationSystem.ViewModels.Users;

public class UserListFilterViewModel
{
    public string? Search { get; set; }
    public string? Role { get; set; }
    public int? DepartmentId { get; set; }
    public bool? IsActive { get; set; }
}