using WorkflowAutomationSystem.ViewModels.Notifications;
using WorkflowAutomationSystem.ViewModels.Shared;

namespace WorkflowAutomationSystem.Interfaces;

public interface INotificationService
{
    Task CreateAsync(
        string recipientUserId,
        string title,
        string message,
        int? workflowRequestId = null,
        string? linkUrl = null);

    Task<PagedResult<NotificationListItemViewModel>> GetForUserAsync(
        string userId, int page, int pageSize);

    Task<int> GetUnreadCountAsync(string userId);

    Task<List<NotificationListItemViewModel>> GetRecentAsync(string userId, int count);

    Task<bool> MarkAsReadAsync(int notificationId, string userId);

    Task<int> MarkAllAsReadAsync(string userId);
}
