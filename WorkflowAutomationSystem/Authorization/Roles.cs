namespace WorkflowAutomationSystem.Authorization;

public static class Roles
{
    public const string Administrator = "Administrator";
    public const string Employee = "Employee";
    public const string Manager = "Manager";
    public const string ITStaff = "IT Staff";

    public static readonly string[] All =
    {
        Administrator, Employee, Manager, ITStaff
    };
}