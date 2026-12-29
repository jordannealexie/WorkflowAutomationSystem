namespace WorkflowAutomationSystem.Models.Enums;

public enum RequestStatus
{
    Draft = 0,
    PendingApproval = 1,
    ReturnedForRevision = 2,
    InProgress = 3,
    Completed = 4,
    Rejected = 5,
    Cancelled = 6,
    Overdue = 7
}