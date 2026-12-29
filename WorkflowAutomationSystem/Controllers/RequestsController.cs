using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.Requests;

namespace WorkflowAutomationSystem.Controllers;

[Authorize]
public class RequestsController : Controller
{
    private readonly IRequestService _requests;
    private readonly UserManager<ApplicationUser> _userManager;

    public RequestsController(
        IRequestService requests,
        UserManager<ApplicationUser> userManager)
    {
        _requests = requests;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? search, string? status, int page = 1, int pageSize = 10)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var isAdmin = User.IsInRole(Roles.Administrator);
        var result = await _requests.GetPagedForUserAsync(user.Id, isAdmin, search, status, page, pageSize);

        ViewBag.Search = search;
        ViewBag.Status = status;

        return View(result);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var templates = await _requests.GetAvailableTemplatesAsync();

        if (!templates.Any())
        {
            TempData["Error"] = "No active published workflow templates with steps are available yet. Please contact an administrator.";
        }

        return View(new RequestCreateViewModel
        {
            Templates = templates
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(50 * 1024 * 1024)]
    public async Task<IActionResult> Create(RequestCreateViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        if (!ModelState.IsValid)
        {
            model.Templates = await _requests.GetAvailableTemplatesAsync();
            return View(model);
        }

        var (success, error, requestId) = await _requests.CreateAsync(model, user.Id, user.FullName);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Unable to submit request.");
            model.Templates = await _requests.GetAvailableTemplatesAsync();
            return View(model);
        }

        TempData["Success"] = "Request submitted successfully.";
        return RedirectToAction(nameof(Details), new { id = requestId });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var isAdmin = User.IsInRole(Roles.Administrator);
        var vm = await _requests.GetDetailsAsync(id, user.Id, isAdmin);

        if (vm is null)
            return NotFound();

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var isAdmin = User.IsInRole(Roles.Administrator);
        var (success, error) = await _requests.CancelAsync(id, user.Id, isAdmin, user.FullName);

        if (!success)
            TempData["Error"] = error ?? "Unable to cancel request.";
        else
            TempData["Success"] = "Request cancelled.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Revise(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var model = await _requests.GetForReviseAsync(id, user.Id);
        if (model is null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(50 * 1024 * 1024)]
    public async Task<IActionResult> Revise(RequestReviseViewModel model)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        if (!ModelState.IsValid)
        {
            var reload = await _requests.GetForReviseAsync(model.Id, user.Id);
            return View(reload ?? model);
        }

        var (success, error) = await _requests.ReviseAsync(model, user.Id, user.FullName);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Unable to revise request.");
            var reload = await _requests.GetForReviseAsync(model.Id, user.Id);
            return View(reload ?? model);
        }

        TempData["Success"] = "Request revised and resubmitted.";
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(50 * 1024 * 1024)]
    public async Task<IActionResult> UploadAttachments(int id, List<IFormFile> files)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var (success, error) = await _requests.AddAttachmentsAsync(id, files, user.Id, user.FullName);

        if (!success)
            TempData["Error"] = error ?? "Unable to upload attachments.";
        else
            TempData["Success"] = "Attachments uploaded.";

        return RedirectToAction(nameof(Details), new { id });
    }
}