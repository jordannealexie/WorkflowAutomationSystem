using WorkflowAutomationSystem.ViewModels.Reports;

namespace WorkflowAutomationSystem.Interfaces;

public interface IReportService
{
    Task<ReportsIndexViewModel> BuildReportAsync(ReportFilterViewModel filter);

    Task<List<ReportRequestRowViewModel>> GetFilteredRequestsAsync(ReportFilterViewModel filter);
}
