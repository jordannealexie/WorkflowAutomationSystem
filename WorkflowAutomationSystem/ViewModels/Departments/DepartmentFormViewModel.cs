using System.ComponentModel.DataAnnotations;

namespace WorkflowAutomationSystem.ViewModels.Departments;

public class DepartmentFormViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}