using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.Models.Enums;

namespace WorkflowAutomationSystem.Interfaces;

public interface IWorkflowEngineService
{
    Task<WorkflowStepInstance> StartWorkflowAsync(
        WorkflowRequest request,
        WorkflowTemplateVersion version,
        CancellationToken cancellationToken = default);

    Task<(bool Success, string? Error)> ProcessApprovalAsync(
        int requestId,
        int stepInstanceId,
        ApprovalDecisionType decision,
        string? comments,
        string actingUserId,
        string actingUserFullName,
        CancellationToken cancellationToken = default);

    Task<(bool Success, string? Error)> CancelWorkflowAsync(
        int requestId,
        string actingUserId,
        string actingUserName,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<(bool Success, string? Error)> CompleteTaskAsync(
        int taskId,
        string actingUserId,
        string actingUserName,
        string? processingNotes,
        CancellationToken cancellationToken = default);
}