namespace WorkflowAutomationSystem.ViewModels.Notifications;

public class NotificationDropdownViewModel
{
    public int UnreadCount { get; set; }
    public List<NotificationListItemViewModel> Recent { get; set; } = new();
}
