using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.Departments;

namespace WorkflowAutomationSystem.Controllers;

[Authorize(Policy = Policies.RequireAdmin)]
public class DepartmentsController : Controller
{
    private readonly IDepartmentService _departments;
    private readonly UserManager<ApplicationUser> _userManager;

    public DepartmentsController(
        IDepartmentService departments,
        UserManager<ApplicationUser> userManager)
    {
        _departments = departments;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? search, int page = 1, int pageSize = 10)
    {
        var result = await _departments.GetPagedAsync(search, page, pageSize);
        ViewBag.Search = search;
        return View(result);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new DepartmentFormViewModel { IsActive = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DepartmentFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var userId = _userManager.GetUserId(User);
        var (success, error, _) = await _departments.CreateAsync(model, userId);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Unable to create department.");
            return View(model);
        }

        TempData["Success"] = "Department created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _departments.GetForEditAsync(id);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(DepartmentFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var userId = _userManager.GetUserId(User);
        var (success, error) = await _departments.UpdateAsync(model, userId);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Unable to update department.");
            return View(model);
        }

        TempData["Success"] = "Department updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var userId = _userManager.GetUserId(User);
        var (success, error) = await _departments.ToggleActiveAsync(id, userId);

        if (!success)
            TempData["Error"] = error ?? "Unable to change department status.";
        else
            TempData["Success"] = "Department status updated.";

        return RedirectToAction(nameof(Index));
    }
}