using System.ComponentModel.DataAnnotations;

namespace WorkflowAutomationSystem.ViewModels.Templates;

public class WorkflowTemplateFormViewModel
{
    public int Id { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 2)]
    [Display(Name = "Template name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [StringLength(100)]
    public string? Category { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Create a new version")]
    public bool CreateNewVersion { get; set; } = false;

    public int CurrentVersionNumber { get; set; } = 1;
    public int VersionCount { get; set; } = 1;

    public List<(int Id, string Name)> Departments { get; set; } = new();
}