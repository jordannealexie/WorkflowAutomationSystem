namespace WorkflowAutomationSystem.Authorization;

public static class Policies
{
    public const string RequireAdmin = "RequireAdmin";
    public const string RequireManager = "RequireManager";
    public const string RequireITStaff = "RequireITStaff";
    public const string RequireEmployee = "RequireEmployee";
    public const string RequireActiveUser = "RequireActiveUser";
}