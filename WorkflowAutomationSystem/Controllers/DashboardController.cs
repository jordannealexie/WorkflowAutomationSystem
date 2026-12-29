using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;

namespace WorkflowAutomationSystem.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly IDashboardService _dashboardService;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(
        IDashboardService dashboardService,
        UserManager<ApplicationUser> userManager)
    {
        _dashboardService = dashboardService;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return RedirectToAction("Login", "Account");

        var isAdmin = User.IsInRole(Roles.Administrator);
        var isManager = User.IsInRole(Roles.Manager);
        var isITStaff = User.IsInRole(Roles.ITStaff);

        var vm = await _dashboardService.GetDashboardAsync(user.Id, isAdmin, isManager, isITStaff);
        return View(vm);
    }
}