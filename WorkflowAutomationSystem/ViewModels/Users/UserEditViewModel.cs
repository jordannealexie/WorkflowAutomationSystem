using System.ComponentModel.DataAnnotations;

namespace WorkflowAutomationSystem.ViewModels.Users;

public class UserEditViewModel
{
    public string Id { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 2)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Job title")]
    public string? JobTitle { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; }

    public List<string> Roles { get; set; } = new();
    public List<string> AvailableRoles { get; set; } = new();
    public List<(int Id, string Name)> Departments { get; set; } = new();
}