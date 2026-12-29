using System.ComponentModel.DataAnnotations;

namespace WorkflowAutomationSystem.ViewModels.Account;

public class ForgotPasswordViewModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}