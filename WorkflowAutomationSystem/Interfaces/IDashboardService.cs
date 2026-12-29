using WorkflowAutomationSystem.ViewModels.Dashboard;

namespace WorkflowAutomationSystem.Interfaces;

public interface IDashboardService
{
    Task<DashboardViewModel> GetDashboardAsync(string userId, bool isAdmin, bool isManager, bool isITStaff);
}