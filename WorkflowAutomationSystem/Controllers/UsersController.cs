using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.Users;

namespace WorkflowAutomationSystem.Controllers;

[Authorize(Policy = Policies.RequireAdmin)]
public class UsersController : Controller
{
    private readonly IUserService _users;
    private readonly IDepartmentService _departments;
    private readonly UserManager<ApplicationUser> _userManager;

    public UsersController(
        IUserService users,
        IDepartmentService departments,
        UserManager<ApplicationUser> userManager)
    {
        _users = users;
        _departments = departments;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(
        string? search, string? role, int? departmentId, bool? isActive,
        int page = 1, int pageSize = 10)
    {
        var filter = new UserListFilterViewModel
        {
            Search = search,
            Role = role,
            DepartmentId = departmentId,
            IsActive = isActive
        };

        var result = await _users.GetPagedAsync(filter, page, pageSize);

        ViewBag.Filter = filter;
        ViewBag.Roles = await _users.GetRoleNamesAsync();
        ViewBag.Departments = await _departments.GetAllAsync();

        return View(result);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var model = await _users.GetForEditAsync(id);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var reload = await _users.GetForEditAsync(model.Id);
            if (reload is not null)
            {
                reload.FullName = model.FullName;
                reload.JobTitle = model.JobTitle;
                reload.DepartmentId = model.DepartmentId;
                reload.IsActive = model.IsActive;
                reload.Roles = model.Roles;
            }
            return View(reload ?? model);
        }

        var actingUserId = _userManager.GetUserId(User);
        var (success, error) = await _users.UpdateAsync(model, actingUserId);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Unable to update user.");
            var reload = await _users.GetForEditAsync(model.Id);
            return View(reload ?? model);
        }

        TempData["Success"] = "User updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var actingUserId = _userManager.GetUserId(User);

        // Prevent deactivating yourself.
        if (id == actingUserId)
        {
            TempData["Error"] = "You cannot deactivate your own account.";
            return RedirectToAction(nameof(Index));
        }

        var (success, error) = await _users.ToggleActiveAsync(id, actingUserId);

        if (!success)
            TempData["Error"] = error ?? "Unable to change user status.";
        else
            TempData["Success"] = "User status updated.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendPasswordReset(string id)
    {
        var actingUserId = _userManager.GetUserId(User);

        var (success, error) = await _users.SendPasswordResetLinkAsync(
            id,
            actingUserId,
            (email, token) =>
            {
                var url = Url.Action(
                    "ResetPassword", "Account",
                    new { email, token },
                    Request.Scheme);
                return url ?? string.Empty;
            });

        if (!success)
            TempData["Error"] = error ?? "Unable to send password reset link.";
        else
            TempData["Success"] = "Password reset link generated (check the application log / Output window in development).";

        return RedirectToAction(nameof(Index));
    }
}