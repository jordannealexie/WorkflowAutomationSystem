using System.ComponentModel.DataAnnotations;

namespace WorkflowAutomationSystem.ViewModels.Requests;

public class RequestCreateViewModel
{
    [Required]
    [Display(Name = "Workflow template")]
    public int WorkflowTemplateVersionId { get; set; }

    [Required]
    [StringLength(250, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; set; }

    public List<(int VersionId, string DisplayName)> Templates { get; set; } = new();

    public List<IFormFile> Attachments { get; set; } = new();
}