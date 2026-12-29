using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.Requests;
using WorkflowAutomationSystem.ViewModels.Shared;

namespace WorkflowAutomationSystem.Interfaces;

public interface IRequestService
{
    Task<List<(int VersionId, string DisplayName)>> GetAvailableTemplatesAsync();

    Task<(bool Success, string? Error, int RequestId)> CreateAsync(
        RequestCreateViewModel model, string requesterId, string requesterFullName);

    Task<PagedResult<RequestListViewModel>> GetPagedForUserAsync(
        string userId, bool isAdmin, string? search, string? status, int page, int pageSize);

    Task<RequestDetailsViewModel?> GetDetailsAsync(int requestId, string userId, bool isAdmin);

    Task<(bool Success, string? Error)> CancelAsync(int requestId, string userId, bool isAdmin, string? performedByName);

    Task<RequestReviseViewModel?> GetForReviseAsync(int requestId, string userId);

    Task<(bool Success, string? Error)> ReviseAsync(RequestReviseViewModel model, string userId, string userName);

    Task<(bool Success, string? Error)> AddAttachmentsAsync(int requestId, List<IFormFile> files, string userId, string userName);

    Task<RequestAttachment?> GetAttachmentForDownloadAsync(int attachmentId, string userId, bool isAdmin);
}