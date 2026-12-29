using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.Notifications;

namespace WorkflowAutomationSystem.Controllers;

[Authorize]
public class NotificationsController : Controller
{
    private readonly INotificationService _notifications;
    private readonly UserManager<ApplicationUser> _userManager;

    public NotificationsController(
        INotificationService notifications,
        UserManager<ApplicationUser> userManager)
    {
        _notifications = notifications;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(int page = 1, int pageSize = 15)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _notifications.GetForUserAsync(user.Id, page, pageSize);
        return View(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetRecent(int count = 8)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var recent = await _notifications.GetRecentAsync(user.Id, count);
        var unread = await _notifications.GetUnreadCountAsync(user.Id);

        return Json(new
        {
            unreadCount = unread,
            recent = recent.Select(n => new
            {
                id = n.Id,
                title = n.Title,
                message = n.Message,
                linkUrl = n.LinkUrl,
                isRead = n.IsRead,
                createdAtUtc = n.CreatedAtUtc
            })
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAsRead(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var ok = await _notifications.MarkAsReadAsync(id, user.Id);
        if (!ok) return NotFound();

        var unread = await _notifications.GetUnreadCountAsync(user.Id);
        return Json(new { success = true, unreadCount = unread });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var count = await _notifications.MarkAllAsReadAsync(user.Id);
        return Json(new { success = true, marked = count, unreadCount = 0 });
    }
}
