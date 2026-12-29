using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.Tasks;

namespace WorkflowAutomationSystem.Controllers;

[Authorize(Roles = $"{Roles.ITStaff},{Roles.Administrator}")]
public class TasksController : Controller
{
    private readonly ITaskService _tasks;
    private readonly UserManager<ApplicationUser> _userManager;

    public TasksController(ITaskService tasks, UserManager<ApplicationUser> userManager)
    {
        _tasks = tasks;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? search, string? status, int page = 1, int pageSize = 10)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var isAdmin = User.IsInRole(Roles.Administrator);
        var result = await _tasks.GetPagedForUserAsync(user.Id, isAdmin, search, status, page, pageSize);

        ViewBag.Search = search;
        ViewBag.Status = status;

        return View(result);
    }

    public async Task<IActionResult> Details(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var isAdmin = User.IsInRole(Roles.Administrator);
        var vm = await _tasks.GetDetailsAsync(id, user.Id, isAdmin);

        if (vm is null) return NotFound();

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var isAdmin = User.IsInRole(Roles.Administrator);
        var (success, error) = await _tasks.StartAsync(id, user.Id, user.FullName, isAdmin);

        if (!success)
            TempData["Error"] = error ?? "Unable to start task.";
        else
            TempData["Success"] = "Task started.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateNotes(int id, string? processingNotes)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var isAdmin = User.IsInRole(Roles.Administrator);
        var (success, error) = await _tasks.UpdateNotesAsync(id, processingNotes, user.Id, isAdmin);

        if (!success)
            TempData["Error"] = error ?? "Unable to update notes.";
        else
            TempData["Success"] = "Processing notes updated.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id, string? processingNotes)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var isAdmin = User.IsInRole(Roles.Administrator);
        var (success, error) = await _tasks.CompleteAsync(id, processingNotes, user.Id, user.FullName, isAdmin);

        if (!success)
            TempData["Error"] = error ?? "Unable to complete task.";
        else
            TempData["Success"] = "Task completed and workflow advanced.";

        return RedirectToAction(nameof(Details), new { id });
    }
}
