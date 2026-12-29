using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.Steps;

namespace WorkflowAutomationSystem.Controllers;

[Authorize(Policy = Policies.RequireAdmin)]
public class WorkflowStepsController : Controller
{
    private readonly IWorkflowStepService _steps;
    private readonly UserManager<ApplicationUser> _userManager;

    public WorkflowStepsController(
        IWorkflowStepService steps,
        UserManager<ApplicationUser> userManager)
    {
        _steps = steps;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(int templateId)
    {
        var model = await _steps.GetStepsForTemplateAsync(templateId);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int templateId)
    {
        var model = await _steps.GetForCreateAsync(templateId);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StepFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            // Reload dropdowns for re-render.
            var reload = await _steps.GetForCreateAsync(model.TemplateId);
            if (reload is not null)
            {
                reload.Name = model.Name;
                reload.Order = model.Order;
                reload.StepType = model.StepType;
                reload.AssignedRole = model.AssignedRole;
                reload.AssignedUserId = model.AssignedUserId;
                reload.Instructions = model.Instructions;
                reload.DueInDays = model.DueInDays;
                reload.RequiresComment = model.RequiresComment;
            }
            return View(reload ?? model);
        }

        var userId = _userManager.GetUserId(User);
        var (success, error) = await _steps.CreateAsync(model, userId);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Unable to create step.");
            var reload = await _steps.GetForCreateAsync(model.TemplateId);
            return View(reload ?? model);
        }

        TempData["Success"] = "Step created.";
        return RedirectToAction(nameof(Index), new { templateId = model.TemplateId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _steps.GetForEditAsync(id);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(StepFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var reload = await _steps.GetForEditAsync(model.Id);
            if (reload is not null)
            {
                reload.Name = model.Name;
                reload.Order = model.Order;
                reload.StepType = model.StepType;
                reload.AssignedRole = model.AssignedRole;
                reload.AssignedUserId = model.AssignedUserId;
                reload.Instructions = model.Instructions;
                reload.DueInDays = model.DueInDays;
                reload.RequiresComment = model.RequiresComment;
            }
            return View(reload ?? model);
        }

        var userId = _userManager.GetUserId(User);
        var (success, error) = await _steps.UpdateAsync(model, userId);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Unable to update step.");
            var reload = await _steps.GetForEditAsync(model.Id);
            return View(reload ?? model);
        }

        TempData["Success"] = "Step updated.";
        return RedirectToAction(nameof(Index), new { templateId = model.TemplateId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int templateId)
    {
        var userId = _userManager.GetUserId(User);
        var (success, error) = await _steps.DeleteAsync(id, userId);

        if (!success)
            TempData["Error"] = error ?? "Unable to delete step.";
        else
            TempData["Success"] = "Step deleted.";

        return RedirectToAction(nameof(Index), new { templateId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Move(int id, bool moveUp, int templateId)
    {
        var userId = _userManager.GetUserId(User);
        var (success, error) = await _steps.MoveAsync(id, moveUp, userId);

        if (!success)
            TempData["Error"] = error ?? "Unable to reorder step.";

        return RedirectToAction(nameof(Index), new { templateId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Publish(int templateId)
    {
        var userId = _userManager.GetUserId(User);
        var (success, error) = await _steps.PublishCurrentVersionAsync(templateId, userId);

        if (!success)
            TempData["Error"] = error ?? "Unable to publish version.";
        else
            TempData["Success"] = "Current version published.";

        return RedirectToAction(nameof(Index), new { templateId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateNewVersion(int templateId)
    {
        var userId = _userManager.GetUserId(User);
        var (success, error) = await _steps.CreateNewVersionAsync(templateId, userId);

        if (!success)
            TempData["Error"] = error ?? "Unable to create new version.";
        else
            TempData["Success"] = "New version created. Previous version preserved for existing requests.";

        return RedirectToAction(nameof(Index), new { templateId });
    }
}