using System.Text;
using WorkflowAutomationSystem.Interfaces;

namespace WorkflowAutomationSystem.Services;

/// <summary>
/// Secure attachment storage:
/// - Stores files in App_Data/Uploads outside wwwroot.
/// - Whitelists extensions and blocks dangerous types.
/// - Limits file size to 10 MB.
/// - Performs lightweight magic-byte validation where feasible.
/// - Generates GUID server-side filenames (prevents path traversal / overwrite).
/// </summary>
public class FileStorageService : IFileStorageService
{
    private const long MaxFileSizeBytes = 10 * 1024 * 1024; // 10 MB

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
        ".txt", ".csv", ".png", ".jpg", ".jpeg", ".gif", ".zip"
    };

    private readonly string _uploadFolder;
    private readonly ILogger<FileStorageService> _logger;

    public FileStorageService(IWebHostEnvironment environment, ILogger<FileStorageService> logger)
    {
        _logger = logger;
        _uploadFolder = Path.Combine(environment.ContentRootPath, "App_Data", "Uploads");
        Directory.CreateDirectory(_uploadFolder);
    }

    public async Task<(string StoredFileName, long SizeBytes, string ContentType)> SaveAsync(
        IFormFile file, CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
            throw new InvalidOperationException("File is empty.");

        if (file.Length > MaxFileSizeBytes)
            throw new InvalidOperationException("File exceeds the 10 MB limit.");

        var originalExtension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(originalExtension) || !AllowedExtensions.Contains(originalExtension))
            throw new InvalidOperationException($"File type '{originalExtension}' is not allowed.");

        // Lightweight content check for common binary formats.
        if (!await IsContentAllowedAsync(file, originalExtension, cancellationToken))
            throw new InvalidOperationException("File content does not match its extension.");

        var storedFileName = $"{Guid.NewGuid():N}{originalExtension.ToLowerInvariant()}";
        var fullPath = Path.Combine(_uploadFolder, storedFileName);

        await using var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.CopyToAsync(stream, cancellationToken);

        var contentType = string.IsNullOrWhiteSpace(file.ContentType)
            ? "application/octet-stream"
            : file.ContentType;

        _logger.LogInformation("Attachment saved: {StoredFileName} ({Size} bytes)", storedFileName, file.Length);

        return (storedFileName, file.Length, contentType);
    }

    public string? ResolvePath(string storedFileName)
    {
        if (string.IsNullOrWhiteSpace(storedFileName))
            return null;

        // Block path traversal and invalid characters.
        if (storedFileName.Contains("..") ||
            storedFileName.Contains('/') ||
            storedFileName.Contains('\\') ||
            storedFileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return null;

        var fullPath = Path.GetFullPath(Path.Combine(_uploadFolder, storedFileName));
        var rootFullPath = Path.GetFullPath(_uploadFolder);

        if (!fullPath.StartsWith(rootFullPath, StringComparison.OrdinalIgnoreCase))
            return null;

        return File.Exists(fullPath) ? fullPath : null;
    }

    public Task DeleteAsync(string storedFileName)
    {
        var path = ResolvePath(storedFileName);
        if (path is not null && File.Exists(path))
        {
            File.Delete(path);
        }
        return Task.CompletedTask;
    }

    private static async Task<bool> IsContentAllowedAsync(IFormFile file, string extension, CancellationToken ct)
    {
        // Magic-byte checks for the most common types. Text/csv/zip are checked loosely.
        var ext = extension.ToLowerInvariant();

        if (ext is ".txt" or ".csv")
            return true;

        if (ext is ".pdf")
            return await StartsWithAsync(file, new byte[] { 0x25, 0x50, 0x44, 0x46 }, ct); // %PDF

        if (ext is ".png")
            return await StartsWithAsync(file, new byte[] { 0x89, 0x50, 0x4E, 0x47 }, ct);

        if (ext is ".jpg" or ".jpeg")
            return await StartsWithAsync(file, new byte[] { 0xFF, 0xD8, 0xFF }, ct);

        if (ext is ".gif")
            return await StartsWithAsync(file, Encoding.ASCII.GetBytes("GIF8"), ct);

        if (ext is ".zip")
            return await StartsWithAsync(file, new byte[] { 0x50, 0x4B }, ct);

        // Office Open XML (.docx/.xlsx/.pptx) are ZIP containers.
        if (ext is ".docx" or ".xlsx" or ".pptx")
            return await StartsWithAsync(file, new byte[] { 0x50, 0x4B }, ct);

        // Legacy Office binary formats have D0 CF 11 E0 header; allow without strict magic check here.
        if (ext is ".doc" or ".xls" or ".ppt")
            return true;

        return false;
    }

    private static async Task<bool> StartsWithAsync(IFormFile file, byte[] signature, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        var buffer = new byte[signature.Length];
        var read = await stream.ReadAsync(buffer.AsMemory(0, signature.Length), ct);
        if (read < signature.Length)
            return false;

        for (var i = 0; i < signature.Length; i++)
            if (buffer[i] != signature[i])
                return false;

        return true;
    }
}