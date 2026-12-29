using System.ComponentModel.DataAnnotations;

namespace WorkflowAutomationSystem.ViewModels.Account;

public class ProfileViewModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 2)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Job title")]
    public string? JobTitle { get; set; }

    public string? DepartmentName { get; set; }
    public IList<string> Roles { get; set; } = new List<string>();
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}