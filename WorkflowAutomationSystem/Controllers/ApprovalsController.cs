using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.Models.Enums;
using WorkflowAutomationSystem.ViewModels.Approvals;

namespace WorkflowAutomationSystem.Controllers;

[Authorize(Roles = $"{Roles.Manager},{Roles.Administrator}")]
public class ApprovalsController : Controller
{
    private readonly IApprovalService _approvals;
    private readonly IWorkflowEngineService _engine;
    private readonly UserManager<ApplicationUser> _userManager;

    public ApprovalsController(
        IApprovalService approvals,
        IWorkflowEngineService engine,
        UserManager<ApplicationUser> userManager)
    {
        _approvals = approvals;
        _engine = engine;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var isAdmin = User.IsInRole(Roles.Administrator);
        var list = await _approvals.GetPendingForUserAsync(user.Id, isAdmin);
        return View(list);
    }

    public async Task<IActionResult> History(int page = 1, int pageSize = 10)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var result = await _approvals.GetProcessedForUserAsync(user.Id, page, pageSize);
        return View(result);
    }

    [HttpGet]
    public async Task<IActionResult> Process(int requestId, int stepInstanceId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var isAdmin = User.IsInRole(Roles.Administrator);
        var isApprover = await _approvals.IsUserApproverForStepAsync(stepInstanceId, user.Id, isAdmin);
        if (!isApprover) return Forbid();

        var step = await _approvals.GetPendingStepAsync(requestId, stepInstanceId);
        if (step is null) return NotFound();

        return View(new ApprovalActionViewModel
        {
            RequestId = requestId,
            StepInstanceId = stepInstanceId,
            RequestNumber = step.RequestNumber,
            StepName = step.StepName,
            RequiresComment = step.RequiresComment
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(ApprovalActionViewModel model, string decision)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        if (!ModelState.IsValid)
            return View("Process", model);

        ApprovalDecisionType parsed;
        if (!Enum.TryParse(decision, true, out parsed))
        {
            ModelState.AddModelError(string.Empty, "Invalid decision.");
            return View("Process", model);
        }

        var (success, error) = await _engine.ProcessApprovalAsync(
            model.RequestId,
            model.StepInstanceId,
            parsed,
            model.Comments,
            user.Id,
            user.FullName);

        if (!success)
        {
            ModelState.AddModelError(string.Empty, error ?? "Unable to process approval.");
            return View("Process", model);
        }

        TempData["Success"] = parsed switch
        {
            ApprovalDecisionType.Approved => "Request approved.",
            ApprovalDecisionType.Rejected => "Request rejected.",
            ApprovalDecisionType.ReturnedForRevision => "Request returned for revision.",
            _ => "Decision recorded."
        };

        return RedirectToAction(nameof(Index));
    }
}