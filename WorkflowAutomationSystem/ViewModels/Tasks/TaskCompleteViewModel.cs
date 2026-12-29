using System.ComponentModel.DataAnnotations;

namespace WorkflowAutomationSystem.ViewModels.Tasks;

public class TaskCompleteViewModel
{
    [Required]
    public int TaskId { get; set; }

    public string TaskTitle { get; set; } = string.Empty;
    public string RequestNumber { get; set; } = string.Empty;

    [StringLength(2000)]
    [Display(Name = "Processing notes")]
    public string? ProcessingNotes { get; set; }
}
