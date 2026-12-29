namespace WorkflowAutomationSystem.Models;

public class RequestAttachment
{
    public int Id { get; set; }
    public int WorkflowRequestId { get; set; }
    public WorkflowRequest WorkflowRequest { get; set; } = null!;

    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string ContentType { get; set; } = string.Empty;

    public string UploadedByUserId { get; set; } = string.Empty;
    public ApplicationUser UploadedByUser { get; set; } = null!;
    public DateTime UploadedAtUtc { get; set; } = DateTime.UtcNow;
}