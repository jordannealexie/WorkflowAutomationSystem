using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Hubs;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.Notifications;
using WorkflowAutomationSystem.ViewModels.Shared;

namespace WorkflowAutomationSystem.Services;

public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<NotificationHub> _hubContext;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(
        ApplicationDbContext db,
        IHubContext<NotificationHub> hubContext,
        ILogger<NotificationService> logger)
    {
        _db = db;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task CreateAsync(
        string recipientUserId,
        string title,
        string message,
        int? workflowRequestId = null,
        string? linkUrl = null)
    {
        if (string.IsNullOrWhiteSpace(recipientUserId))
            return;

        var entity = new Notification
        {
            RecipientUserId = recipientUserId,
            Title = title,
            Message = message,
            WorkflowRequestId = workflowRequestId,
            LinkUrl = linkUrl,
            IsRead = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Notifications.Add(entity);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Notification created for {Recipient}: {Title}", recipientUserId, title);

        try
        {
            var unread = await _db.Notifications
                .Where(n => n.RecipientUserId == recipientUserId && !n.IsRead)
                .CountAsync();

            await _hubContext.Clients.Group($"user:{recipientUserId}")
                .SendAsync("ReceiveNotification", new
                {
                    id = entity.Id,
                    title = entity.Title,
                    message = entity.Message,
                    linkUrl = entity.LinkUrl,
                    workflowRequestId = entity.WorkflowRequestId,
                    createdAtUtc = entity.CreatedAtUtc,
                    unreadCount = unread
                });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "SignalR push failed for notification {NotificationId}", entity.Id);
        }
    }

    public async Task<PagedResult<NotificationListItemViewModel>> GetForUserAsync(
        string userId, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Notifications
            .AsNoTracking()
            .Where(n => n.RecipientUserId == userId);

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(n => n.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(n => new NotificationListItemViewModel
            {
                Id = n.Id,
                Title = n.Title,
                Message = n.Message,
                LinkUrl = n.LinkUrl,
                WorkflowRequestId = n.WorkflowRequestId,
                IsRead = n.IsRead,
                CreatedAtUtc = n.CreatedAtUtc
            })
            .ToListAsync();

        return PagedResult<NotificationListItemViewModel>.Create(items, total, page, pageSize);
    }

    public async Task<int> GetUnreadCountAsync(string userId)
    {
        return await _db.Notifications
            .AsNoTracking()
            .CountAsync(n => n.RecipientUserId == userId && !n.IsRead);
    }

    public async Task<List<NotificationListItemViewModel>> GetRecentAsync(string userId, int count)
    {
        count = Math.Clamp(count, 1, 20);

        return await _db.Notifications
            .AsNoTracking()
            .Where(n => n.RecipientUserId == userId)
            .OrderByDescending(n => n.CreatedAtUtc)
            .Take(count)
            .Select(n => new NotificationListItemViewModel
            {
                Id = n.Id,
                Title = n.Title,
                Message = n.Message,
                LinkUrl = n.LinkUrl,
                WorkflowRequestId = n.WorkflowRequestId,
                IsRead = n.IsRead,
                CreatedAtUtc = n.CreatedAtUtc
            })
            .ToListAsync();
    }

    public async Task<bool> MarkAsReadAsync(int notificationId, string userId)
    {
        var notification = await _db.Notifications
            .FirstOrDefaultAsync(n => n.Id == notificationId && n.RecipientUserId == userId);

        if (notification is null)
            return false;

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAtUtc = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }

        return true;
    }

    public async Task<int> MarkAllAsReadAsync(string userId)
    {
        var unread = await _db.Notifications
            .Where(n => n.RecipientUserId == userId && !n.IsRead)
            .ToListAsync();

        if (unread.Count == 0)
            return 0;

        foreach (var n in unread)
        {
            n.IsRead = true;
            n.ReadAtUtc = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        return unread.Count;
    }
}
