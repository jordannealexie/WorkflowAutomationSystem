using WorkflowAutomationSystem.Interfaces;

namespace WorkflowAutomationSystem.Services;

/// <summary>
/// Development-only email sender. Writes the email content to Serilog
/// so the reset link can be copied from the Output/Logs.
/// Production should replace this with a real SMTP/provider implementation.
/// </summary>
public class DevEmailSender : IEmailSender
{
    private readonly ILogger<DevEmailSender> _logger;

    public DevEmailSender(ILogger<DevEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(string to, string subject, string htmlBody)
    {
        _logger.LogInformation(
            "DEV EMAIL -> To: {To} | Subject: {Subject} | Body: {Body}",
            to, subject, htmlBody);
        return Task.CompletedTask;
    }
}