using System.ComponentModel.DataAnnotations;

namespace WorkflowAutomationSystem.ViewModels.Requests;

public class RequestReviseViewModel
{
    public int Id { get; set; }
    public string RequestNumber { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public string? ReturnedComments { get; set; }

    [Required]
    [StringLength(250, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000)]
    public string? Description { get; set; }

    public List<IFormFile> Attachments { get; set; } = new();

    public List<RequestAttachmentViewModel> ExistingAttachments { get; set; } = new();
}