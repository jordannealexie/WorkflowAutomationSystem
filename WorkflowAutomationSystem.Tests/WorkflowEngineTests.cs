using Xunit;
using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.Models.Enums;
using WorkflowAutomationSystem.Services;

namespace WorkflowAutomationSystem.Tests;

public class WorkflowEngineTests
{
    [Fact]
    public async Task Approval_AdvancesWorkflow_ToNextStep()
    {
        using var factory = new TestDbFactory();
        var (db, userManager, _) = await factory.CreateWithSeedAsync();

        var employee = await db.Users.FirstAsync(u => u.Email == "employee@test.local");
        var manager = await db.Users.FirstAsync(u => u.Email == "manager@test.local");

        var template = new WorkflowTemplate { Name = "Test", IsActive = true };
        template.Versions.Add(new WorkflowTemplateVersion
        {
            VersionNumber = 1,
            IsCurrent = true,
            IsPublished = true,
            Steps =
            {
                new WorkflowStepDefinition { Name = "Manager Approval", Order = 1, StepType = StepType.Approval, AssignedRole = "Manager" },
                new WorkflowStepDefinition { Name = "Completion", Order = 2, StepType = StepType.Completion }
            }
        });
        db.WorkflowTemplates.Add(template);
        await db.SaveChangesAsync();

        var version = await db.WorkflowTemplateVersions.Include(v => v.Steps).FirstAsync();
        var request = new WorkflowRequest
        {
            RequestNumber = "REQ-TEST-0001",
            Title = "Test Request",
            WorkflowTemplateVersionId = version.Id,
            RequesterId = employee.Id,
            Status = RequestStatus.PendingApproval,
            SubmittedAtUtc = DateTime.UtcNow
        };
        db.WorkflowRequests.Add(request);
        await db.SaveChangesAsync();

        var engine = new WorkflowEngineService(db, userManager, new NoopNotifications(), new NoopAudit(), Microsoft.Extensions.Logging.Abstractions.NullLogger<WorkflowEngineService>.Instance);
        var stepInstance = await engine.StartWorkflowAsync(request, version);

        var (ok, err) = await engine.ProcessApprovalAsync(
            request.Id, stepInstance.Id, ApprovalDecisionType.Approved,
            "Looks good", manager.Id, manager.FullName);

        Assert.True(ok, err);

        var updated = await db.WorkflowRequests.Include(r => r.StepInstances).FirstAsync(r => r.Id == request.Id);
        Assert.Equal(RequestStatus.Completed, updated.Status);
        Assert.Contains(updated.StepInstances, s => s.Status == StepInstanceStatus.Approved);
    }

    [Fact]
    public async Task Approval_WithReject_MarksRequestRejected()
    {
        using var factory = new TestDbFactory();
        var (db, userManager, _) = await factory.CreateWithSeedAsync();

        var employee = await db.Users.FirstAsync(u => u.Email == "employee@test.local");
        var manager = await db.Users.FirstAsync(u => u.Email == "manager@test.local");

        var template = new WorkflowTemplate { Name = "Test", IsActive = true };
        template.Versions.Add(new WorkflowTemplateVersion
        {
            VersionNumber = 1,
            IsCurrent = true,
            IsPublished = true,
            Steps =
            {
                new WorkflowStepDefinition { Name = "Manager Approval", Order = 1, StepType = StepType.Approval, AssignedRole = "Manager" }
            }
        });
        db.WorkflowTemplates.Add(template);
        await db.SaveChangesAsync();

        var version = await db.WorkflowTemplateVersions.Include(v => v.Steps).FirstAsync();
        var request = new WorkflowRequest
        {
            RequestNumber = "REQ-TEST-0002",
            Title = "Test Reject",
            WorkflowTemplateVersionId = version.Id,
            RequesterId = employee.Id,
            Status = RequestStatus.PendingApproval,
            SubmittedAtUtc = DateTime.UtcNow
        };
        db.WorkflowRequests.Add(request);
        await db.SaveChangesAsync();

        var engine = new WorkflowEngineService(db, userManager, new NoopNotifications(), new NoopAudit(), Microsoft.Extensions.Logging.Abstractions.NullLogger<WorkflowEngineService>.Instance);
        var stepInstance = await engine.StartWorkflowAsync(request, version);

        var (ok, err) = await engine.ProcessApprovalAsync(
            request.Id, stepInstance.Id, ApprovalDecisionType.Rejected,
            "Nope", manager.Id, manager.FullName);

        Assert.True(ok, err);

        var updated = await db.WorkflowRequests.FirstAsync(r => r.Id == request.Id);
        Assert.Equal(RequestStatus.Rejected, updated.Status);
    }

    [Fact]
    public async Task DuplicateApproval_OnSameStep_Fails()
    {
        using var factory = new TestDbFactory();
        var (db, userManager, _) = await factory.CreateWithSeedAsync();

        var employee = await db.Users.FirstAsync(u => u.Email == "employee@test.local");
        var manager = await db.Users.FirstAsync(u => u.Email == "manager@test.local");

        var template = new WorkflowTemplate { Name = "Test", IsActive = true };
        template.Versions.Add(new WorkflowTemplateVersion
        {
            VersionNumber = 1,
            IsCurrent = true,
            IsPublished = true,
            Steps =
            {
                new WorkflowStepDefinition { Name = "Manager Approval", Order = 1, StepType = StepType.Approval, AssignedRole = "Manager" },
                new WorkflowStepDefinition { Name = "Completion", Order = 2, StepType = StepType.Completion }
            }
        });
        db.WorkflowTemplates.Add(template);
        await db.SaveChangesAsync();

        var version = await db.WorkflowTemplateVersions.Include(v => v.Steps).FirstAsync();
        var request = new WorkflowRequest
        {
            RequestNumber = "REQ-TEST-0003",
            Title = "Duplicate Test",
            WorkflowTemplateVersionId = version.Id,
            RequesterId = employee.Id,
            Status = RequestStatus.PendingApproval,
            SubmittedAtUtc = DateTime.UtcNow
        };
        db.WorkflowRequests.Add(request);
        await db.SaveChangesAsync();

        var engine = new WorkflowEngineService(db, userManager, new NoopNotifications(), new NoopAudit(), Microsoft.Extensions.Logging.Abstractions.NullLogger<WorkflowEngineService>.Instance);
        var stepInstance = await engine.StartWorkflowAsync(request, version);

        var first = await engine.ProcessApprovalAsync(request.Id, stepInstance.Id, ApprovalDecisionType.Approved, "ok", manager.Id, manager.FullName);
        Assert.True(first.Success);

        var second = await engine.ProcessApprovalAsync(request.Id, stepInstance.Id, ApprovalDecisionType.Approved, "again", manager.Id, manager.FullName);
        Assert.False(second.Success);
    }

    [Fact]
    public async Task UnauthorizedApprover_IsRejected()
    {
        using var factory = new TestDbFactory();
        var (db, userManager, _) = await factory.CreateWithSeedAsync();

        var employee = await db.Users.FirstAsync(u => u.Email == "employee@test.local");

        var template = new WorkflowTemplate { Name = "Test", IsActive = true };
        template.Versions.Add(new WorkflowTemplateVersion
        {
            VersionNumber = 1,
            IsCurrent = true,
            IsPublished = true,
            Steps =
            {
                new WorkflowStepDefinition { Name = "Manager Approval", Order = 1, StepType = StepType.Approval, AssignedRole = "Manager" }
            }
        });
        db.WorkflowTemplates.Add(template);
        await db.SaveChangesAsync();

        var version = await db.WorkflowTemplateVersions.Include(v => v.Steps).FirstAsync();
        var request = new WorkflowRequest
        {
            RequestNumber = "REQ-TEST-0004",
            Title = "Unauthorized Test",
            WorkflowTemplateVersionId = version.Id,
            RequesterId = employee.Id,
            Status = RequestStatus.PendingApproval,
            SubmittedAtUtc = DateTime.UtcNow
        };
        db.WorkflowRequests.Add(request);
        await db.SaveChangesAsync();

        var engine = new WorkflowEngineService(db, userManager, new NoopNotifications(), new NoopAudit(), Microsoft.Extensions.Logging.Abstractions.NullLogger<WorkflowEngineService>.Instance);
        var stepInstance = await engine.StartWorkflowAsync(request, version);

        var (ok, err) = await engine.ProcessApprovalAsync(request.Id, stepInstance.Id, ApprovalDecisionType.Approved, "hack", employee.Id, employee.FullName);

        Assert.False(ok);
    }

    [Fact]
    public async Task CancelWorkflow_CancelsPendingSteps()
    {
        using var factory = new TestDbFactory();
        var (db, userManager, _) = await factory.CreateWithSeedAsync();

        var employee = await db.Users.FirstAsync(u => u.Email == "employee@test.local");

        var template = new WorkflowTemplate { Name = "Test", IsActive = true };
        template.Versions.Add(new WorkflowTemplateVersion
        {
            VersionNumber = 1,
            IsCurrent = true,
            IsPublished = true,
            Steps =
            {
                new WorkflowStepDefinition { Name = "Manager Approval", Order = 1, StepType = StepType.Approval, AssignedRole = "Manager" }
            }
        });
        db.WorkflowTemplates.Add(template);
        await db.SaveChangesAsync();

        var version = await db.WorkflowTemplateVersions.Include(v => v.Steps).FirstAsync();
        var request = new WorkflowRequest
        {
            RequestNumber = "REQ-TEST-0005",
            Title = "Cancel Test",
            WorkflowTemplateVersionId = version.Id,
            RequesterId = employee.Id,
            Status = RequestStatus.PendingApproval,
            SubmittedAtUtc = DateTime.UtcNow
        };
        db.WorkflowRequests.Add(request);
        await db.SaveChangesAsync();

        var engine = new WorkflowEngineService(db, userManager, new NoopNotifications(), new NoopAudit(), Microsoft.Extensions.Logging.Abstractions.NullLogger<WorkflowEngineService>.Instance);
        await engine.StartWorkflowAsync(request, version);

        var (ok, err) = await engine.CancelWorkflowAsync(request.Id, employee.Id, employee.FullName, false);
        Assert.True(ok, err);

        var updated = await db.WorkflowRequests.Include(r => r.StepInstances).FirstAsync(r => r.Id == request.Id);
        Assert.Equal(RequestStatus.Cancelled, updated.Status);
        Assert.All(updated.StepInstances, s => Assert.Equal(StepInstanceStatus.Cancelled, s.Status));
    }

    private class NoopNotifications : INotificationService
    {
        public Task CreateAsync(string recipientUserId, string title, string message, int? workflowRequestId = null, string? linkUrl = null) => Task.CompletedTask;
        public Task<WorkflowAutomationSystem.ViewModels.Shared.PagedResult<WorkflowAutomationSystem.ViewModels.Notifications.NotificationListItemViewModel>> GetForUserAsync(string userId, int page, int pageSize) => throw new NotImplementedException();
        public Task<int> GetUnreadCountAsync(string userId) => Task.FromResult(0);
        public Task<List<WorkflowAutomationSystem.ViewModels.Notifications.NotificationListItemViewModel>> GetRecentAsync(string userId, int count) => Task.FromResult(new List<WorkflowAutomationSystem.ViewModels.Notifications.NotificationListItemViewModel>());
        public Task<bool> MarkAsReadAsync(int notificationId, string userId) => Task.FromResult(true);
        public Task<int> MarkAllAsReadAsync(string userId) => Task.FromResult(0);
    }

    private class NoopAudit : IAuditService
    {
        public Task LogAsync(string entityName, string entityId, string action, string? details = null, string? performedByUserId = null) => Task.CompletedTask;
        public Task<WorkflowAutomationSystem.ViewModels.Shared.PagedResult<WorkflowAutomationSystem.ViewModels.AuditLogs.AuditLogListItemViewModel>> GetPagedAsync(WorkflowAutomationSystem.ViewModels.AuditLogs.AuditLogFilterViewModel filter, int page, int pageSize) => throw new NotImplementedException();
        public Task<WorkflowAutomationSystem.ViewModels.AuditLogs.AuditLogDetailsViewModel?> GetByIdAsync(int id) => Task.FromResult<WorkflowAutomationSystem.ViewModels.AuditLogs.AuditLogDetailsViewModel?>(null);
        public Task<List<string>> GetDistinctEntityNamesAsync() => Task.FromResult(new List<string>());
        public Task<List<string>> GetDistinctActionsAsync() => Task.FromResult(new List<string>());
    }
}

