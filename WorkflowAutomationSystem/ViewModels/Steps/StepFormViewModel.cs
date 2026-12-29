using System.ComponentModel.DataAnnotations;

namespace WorkflowAutomationSystem.ViewModels.Steps;

public class StepFormViewModel
{
    public int Id { get; set; }

    public int TemplateId { get; set; }
    public string TemplateName { get; set; } = string.Empty;

    public int WorkflowTemplateVersionId { get; set; }
    public int VersionNumber { get; set; }
    public bool VersionIsPublished { get; set; }

    [Required]
    [StringLength(200, MinimumLength = 2)]
    [Display(Name = "Step name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Order")]
    [Range(1, 999)]
    public int Order { get; set; } = 1;

    [Display(Name = "Step type")]
    public WorkflowAutomationSystem.Models.Enums.StepType StepType { get; set; }
        = WorkflowAutomationSystem.Models.Enums.StepType.Approval;

    [StringLength(100)]
    [Display(Name = "Assigned role")]
    public string? AssignedRole { get; set; }

    [Display(Name = "Assigned user (optional)")]
    public string? AssignedUserId { get; set; }

    [StringLength(1000)]
    public string? Instructions { get; set; }

    [Range(1, 365)]
    [Display(Name = "Due in (days)")]
    public int? DueInDays { get; set; }

    [Display(Name = "Requires comment")]
    public bool RequiresComment { get; set; }

    public List<string> AvailableRoles { get; set; } = new();
    public List<(string Id, string Name)> AvailableUsers { get; set; } = new();
}