using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.ViewModels.AuditLogs;

namespace WorkflowAutomationSystem.Controllers;

[Authorize(Policy = Policies.RequireAdmin)]
public class AuditLogsController : Controller
{
    private readonly IAuditService _audit;

    public AuditLogsController(IAuditService audit)
    {
        _audit = audit;
    }

    public async Task<IActionResult> Index(
        string? search, string? entityName, string? action,
        DateTime? fromUtc, DateTime? toUtc, int page = 1, int pageSize = 20)
    {
        var filter = new AuditLogFilterViewModel
        {
            Search = search,
            EntityName = entityName,
            Action = action,
            FromUtc = fromUtc,
            ToUtc = toUtc
        };

        var result = await _audit.GetPagedAsync(filter, page, pageSize);

        ViewBag.Filter = filter;
        ViewBag.EntityNames = await _audit.GetDistinctEntityNamesAsync();
        ViewBag.Actions = await _audit.GetDistinctActionsAsync();

        return View(result);
    }

    public async Task<IActionResult> Details(int id)
    {
        var model = await _audit.GetByIdAsync(id);
        if (model is null)
            return NotFound();

        return View(model);
    }
}
