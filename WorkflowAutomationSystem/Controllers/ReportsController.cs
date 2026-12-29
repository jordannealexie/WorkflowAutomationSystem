using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.ViewModels.Reports;

namespace WorkflowAutomationSystem.Controllers;

[Authorize(Policy = Policies.RequireAdmin)]
public class ReportsController : Controller
{
    private readonly IReportService _reports;

    public ReportsController(IReportService reports)
    {
        _reports = reports;
    }

    public async Task<IActionResult> Index(
        DateTime? fromUtc, DateTime? toUtc, int? departmentId,
        string? status, int? workflowTemplateId, string? assignedUserId)
    {
        var filter = new ReportFilterViewModel
        {
            FromUtc = fromUtc,
            ToUtc = toUtc,
            DepartmentId = departmentId,
            Status = status,
            WorkflowTemplateId = workflowTemplateId,
            AssignedUserId = assignedUserId
        };

        var model = await _reports.BuildReportAsync(filter);
        return View(model);
    }

    public async Task<IActionResult> ExportCsv(
        DateTime? fromUtc, DateTime? toUtc, int? departmentId,
        string? status, int? workflowTemplateId, string? assignedUserId)
    {
        var filter = new ReportFilterViewModel
        {
            FromUtc = fromUtc,
            ToUtc = toUtc,
            DepartmentId = departmentId,
            Status = status,
            WorkflowTemplateId = workflowTemplateId,
            AssignedUserId = assignedUserId
        };

        var rows = await _reports.GetFilteredRequestsAsync(filter);

        var sb = new StringBuilder();
        sb.AppendLine("RequestNumber,Title,Template,Department,Requester,Status,SubmittedAtUtc,CompletedAtUtc,HoursToComplete");

        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                Csv(r.RequestNumber),
                Csv(r.Title),
                Csv(r.TemplateName),
                Csv(r.DepartmentName),
                Csv(r.RequesterName),
                Csv(r.Status),
                Csv(r.SubmittedAtUtc.ToString("yyyy-MM-dd HH:mm:ss")),
                Csv(r.CompletedAtUtc?.ToString("yyyy-MM-dd HH:mm:ss")),
                Csv(r.HoursToComplete?.ToString("F2"))));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        var fileName = $"FlowForge-Requests-{DateTime.UtcNow:yyyyMMdd-HHmmss}.csv";
        return File(bytes, "text/csv", fileName);
    }

    private static string Csv(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (value.Contains(",") || value.Contains("\"") || value.Contains("\n") || value.Contains("\r"))
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        return value;
    }
}
