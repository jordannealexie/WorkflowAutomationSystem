using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.Templates;

namespace WorkflowAutomationSystem.Controllers;

[Authorize(Policy = Policies.RequireAdmin)]
public class WorkflowTemplatesController : Controller
{
    private readonly IWorkflowTemplateService _service;
    private readonly IDepartmentService _departments;
    private readonly UserManager<ApplicationUser> _userManager;

    public WorkflowTemplatesController(
        IWorkflowTemplateService service,
        IDepartmentService departments,
        UserManager<ApplicationUser> userManager)
    {
        _service = service;
        _departments = departments;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(
        string? search, string? category, int? departmentId, bool? isActive,
        int page = 1, int pageSize = 10)
    {
        var result = await _service.GetPagedAsync(search, category, departmentId, isActive, page, pageSize);

        ViewBag.Search = search;
        ViewBag.Category = category;
        ViewBag.DepartmentId = departmentId;
        ViewBag.IsActive = isActive;
        ViewBag.Categories = await _service.GetCategoriesAsync();
        ViewBag.Departments = await _departments.GetAllAsync();

        return View(result);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new WorkflowTemplateFormViewModel
        {
            IsActive = true,
            Departments = (await _departments.GetAllAsync())
                .Where(d => d.IsActive)
                .Select(d => (d.Id, d.Name))
                .ToList()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WorkflowTemplateFormViewModel model)
    {
        model.Departments = (await _departments.GetAllAsync())
            .Where(d => d.IsActive)
            .Select(d => (d.Id, d.Name))
            .ToList();

        if (!ModelState.IsValid)
            return View(model);

        var userId = _userManager.GetUserId(User);
        var (success, error, _) = await _service.CreateAsync(model, userId);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Unable to create template.");
            return View(model);
        }

        TempData["Success"] = "Workflow template created with version 1.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _service.GetForEditAsync(id);
        if (model is null)
            return NotFound();

        model.Departments = (await _departments.GetAllAsync())
            .Where(d => d.IsActive || d.Id == model.DepartmentId)
            .Select(d => (d.Id, d.Name))
            .ToList();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(WorkflowTemplateFormViewModel model)
    {
        model.Departments = (await _departments.GetAllAsync())
            .Where(d => d.IsActive || d.Id == model.DepartmentId)
            .Select(d => (d.Id, d.Name))
            .ToList();

        if (!ModelState.IsValid)
            return View(model);

        var userId = _userManager.GetUserId(User);
        var (success, error) = await _service.UpdateTemplateAsync(model, model.CreateNewVersion, userId);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Unable to update template.");
            return View(model);
        }

        TempData["Success"] = model.CreateNewVersion
            ? "Template updated and a new version created."
            : "Template updated.";

        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var model = await _service.GetDetailsAsync(id);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var userId = _userManager.GetUserId(User);
        var (success, error) = await _service.ToggleActiveAsync(id, userId);

        if (!success)
            TempData["Error"] = error ?? "Unable to change template status.";
        else
            TempData["Success"] = "Template status updated.";

        return RedirectToAction(nameof(Index));
    }
}