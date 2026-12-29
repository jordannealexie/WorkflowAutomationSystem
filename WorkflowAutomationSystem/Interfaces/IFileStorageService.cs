namespace WorkflowAutomationSystem.Interfaces;

public interface IFileStorageService
{
    /// <summary>
    /// Saves an uploaded file safely outside wwwroot. Returns the generated
    /// stored file name, size, and content type. Throws InvalidOperationException
    /// when the file is rejected (size, extension, or content validation).
    /// </summary>
    Task<(string StoredFileName, long SizeBytes, string ContentType)> SaveAsync(
        IFormFile file, CancellationToken cancellationToken = default);

    /// <summary>
    /// Resolves the full physical path for an attachment while blocking path traversal.
    /// Returns null when the path is invalid or outside the uploads folder.
    /// </summary>
    string? ResolvePath(string storedFileName);

    /// <summary>Deletes a stored file if it exists.</summary>
    Task DeleteAsync(string storedFileName);
}