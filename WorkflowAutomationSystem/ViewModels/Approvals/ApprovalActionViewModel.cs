using System.ComponentModel.DataAnnotations;

namespace WorkflowAutomationSystem.ViewModels.Approvals;

public class ApprovalActionViewModel
{
    [Required]
    public int RequestId { get; set; }

    [Required]
    public int StepInstanceId { get; set; }

    public string RequestNumber { get; set; } = string.Empty;
    public string StepName { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Comments { get; set; }

    public bool RequiresComment { get; set; }
}
