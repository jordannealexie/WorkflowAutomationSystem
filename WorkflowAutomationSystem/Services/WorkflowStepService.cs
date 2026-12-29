using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.Models.Enums;
using WorkflowAutomationSystem.ViewModels.Steps;

namespace WorkflowAutomationSystem.Services;

public class WorkflowStepService : IWorkflowStepService
{
    private readonly ApplicationDbContext _db;
    private readonly IAuditService _audit;

    public WorkflowStepService(ApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<StepListViewModel?> GetStepsForTemplateAsync(int templateId)
    {
        var template = await _db.WorkflowTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == templateId);

        if (template is null)
            return null;

        var version = await _db.WorkflowTemplateVersions
            .Include(v => v.Steps)
                .ThenInclude(s => s.AssignedUser)
            .AsNoTracking()
            .Where(v => v.WorkflowTemplateId == templateId && v.IsCurrent)
            .OrderByDescending(v => v.VersionNumber)
            .FirstOrDefaultAsync();

        if (version is null)
            return null;

        var hasPinnedRequests = await _db.WorkflowRequests
            .AnyAsync(r => r.WorkflowTemplateVersionId == version.Id);

        return new StepListViewModel
        {
            TemplateId = template.Id,
            TemplateName = template.Name,
            VersionId = version.Id,
            VersionNumber = version.VersionNumber,
            IsPublished = version.IsPublished,
            IsCurrent = version.IsCurrent,
            HasPinnedRequests = hasPinnedRequests,
            Steps = version.Steps
                .OrderBy(s => s.Order)
                .Select(s => new WorkflowStepDefinitionViewModel
                {
                    Id = s.Id,
                    WorkflowTemplateVersionId = s.WorkflowTemplateVersionId,
                    Name = s.Name,
                    Order = s.Order,
                    StepType = s.StepType.ToString(),
                    AssignedRole = s.AssignedRole,
                    AssignedUserId = s.AssignedUserId,
                    AssignedUserName = s.AssignedUser?.FullName,
                    Instructions = s.Instructions,
                    DueInDays = s.DueInDays,
                    RequiresComment = s.RequiresComment
                })
                .ToList()
        };
    }

    public async Task<StepFormViewModel?> GetForCreateAsync(int templateId)
    {
        var template = await _db.WorkflowTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == templateId);

        if (template is null)
            return null;

        var version = await _db.WorkflowTemplateVersions
            .Include(v => v.Steps)
            .AsNoTracking()
            .Where(v => v.WorkflowTemplateId == templateId && v.IsCurrent)
            .OrderByDescending(v => v.VersionNumber)
            .FirstOrDefaultAsync();

        if (version is null)
            return null;

        var nextOrder = version.Steps.Any() ? version.Steps.Max(s => s.Order) + 1 : 1;

        var model = new StepFormViewModel
        {
            TemplateId = template.Id,
            TemplateName = template.Name,
            WorkflowTemplateVersionId = version.Id,
            VersionNumber = version.VersionNumber,
            VersionIsPublished = version.IsPublished,
            Order = nextOrder,
            StepType = StepType.Approval
        };

        await PopulateDropdownsAsync(model);
        return model;
    }

    public async Task<(bool Success, string? Error)> CreateAsync(StepFormViewModel model, string? performedByUserId)
    {
        var version = await _db.WorkflowTemplateVersions
            .Include(v => v.Steps)
            .FirstOrDefaultAsync(v => v.Id == model.WorkflowTemplateVersionId);

        if (version is null)
            return (false, "Workflow template version not found.");

        // Business rule: once requests pin to this version, structure cannot be mutated.
        var hasPinnedRequests = await _db.WorkflowRequests
            .AnyAsync(r => r.WorkflowTemplateVersionId == version.Id);

        if (hasPinnedRequests)
            return (false, "This version already has requests pinned to it. Create a new version before modifying steps.");

        // Normalize order: shift existing steps at/after the requested order by +1
        if (version.Steps.Any(s => s.Order == model.Order))
        {
            foreach (var s in version.Steps.Where(s => s.Order >= model.Order))
                s.Order += 1;
        }

        var step = new WorkflowStepDefinition
        {
            WorkflowTemplateVersionId = version.Id,
            Name = model.Name.Trim(),
            Order = model.Order,
            StepType = model.StepType,
            AssignedRole = NormalizeAssignedRole(model.AssignedRole, model.StepType),
            AssignedUserId = NormalizeAssignedUser(model.AssignedUserId, model.StepType),
            Instructions = model.Instructions?.Trim(),
            DueInDays = model.DueInDays,
            RequiresComment = model.RequiresComment
        };

        _db.WorkflowStepDefinitions.Add(step);
        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            nameof(WorkflowStepDefinition),
            step.Id.ToString(),
            "WorkflowStepCreated",
            $"Step '{step.Name}' (order {step.Order}, type {step.StepType}) added to template version {version.VersionNumber}.",
            performedByUserId);

        return (true, null);
    }

    public async Task<StepFormViewModel?> GetForEditAsync(int stepId)
    {
        var step = await _db.WorkflowStepDefinitions
            .Include(s => s.WorkflowTemplateVersion)
                .ThenInclude(v => v.WorkflowTemplate)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == stepId);

        if (step is null)
            return null;

        var model = new StepFormViewModel
        {
            Id = step.Id,
            TemplateId = step.WorkflowTemplateVersion.WorkflowTemplateId,
            TemplateName = step.WorkflowTemplateVersion.WorkflowTemplate.Name,
            WorkflowTemplateVersionId = step.WorkflowTemplateVersionId,
            VersionNumber = step.WorkflowTemplateVersion.VersionNumber,
            VersionIsPublished = step.WorkflowTemplateVersion.IsPublished,
            Name = step.Name,
            Order = step.Order,
            StepType = step.StepType,
            AssignedRole = step.AssignedRole,
            AssignedUserId = step.AssignedUserId,
            Instructions = step.Instructions,
            DueInDays = step.DueInDays,
            RequiresComment = step.RequiresComment
        };

        await PopulateDropdownsAsync(model);
        return model;
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(StepFormViewModel model, string? performedByUserId)
    {
        var step = await _db.WorkflowStepDefinitions
            .Include(s => s.WorkflowTemplateVersion)
                .ThenInclude(v => v.Steps)
            .FirstOrDefaultAsync(s => s.Id == model.Id);

        if (step is null)
            return (false, "Step not found.");

        var hasPinnedRequests = await _db.WorkflowRequests
            .AnyAsync(r => r.WorkflowTemplateVersionId == step.WorkflowTemplateVersionId);

        if (hasPinnedRequests)
            return (false, "This version already has requests pinned to it. Create a new version before modifying steps.");

        // Reorder if the order changed
        if (step.Order != model.Order)
        {
            var siblings = step.WorkflowTemplateVersion.Steps
                .Where(s => s.Id != step.Id)
                .OrderBy(s => s.Order)
                .ToList();

            var targetOrder = model.Order;
            var oldOrder = step.Order;

            if (targetOrder < oldOrder)
            {
                foreach (var s in siblings.Where(s => s.Order >= targetOrder && s.Order < oldOrder))
                    s.Order += 1;
            }
            else if (targetOrder > oldOrder)
            {
                foreach (var s in siblings.Where(s => s.Order > oldOrder && s.Order <= targetOrder))
                    s.Order -= 1;
            }

            step.Order = targetOrder;
        }

        step.Name = model.Name.Trim();
        step.StepType = model.StepType;
        step.AssignedRole = NormalizeAssignedRole(model.AssignedRole, model.StepType);
        step.AssignedUserId = NormalizeAssignedUser(model.AssignedUserId, model.StepType);
        step.Instructions = model.Instructions?.Trim();
        step.DueInDays = model.DueInDays;
        step.RequiresComment = model.RequiresComment;

        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            nameof(WorkflowStepDefinition),
            step.Id.ToString(),
            "WorkflowStepUpdated",
            $"Step '{step.Name}' updated (order {step.Order}, type {step.StepType}).",
            performedByUserId);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int stepId, string? performedByUserId)
    {
        var step = await _db.WorkflowStepDefinitions
            .Include(s => s.WorkflowTemplateVersion)
                .ThenInclude(v => v.Steps)
            .FirstOrDefaultAsync(s => s.Id == stepId);

        if (step is null)
            return (false, "Step not found.");

        var versionId = step.WorkflowTemplateVersionId;

        var hasPinnedRequests = await _db.WorkflowRequests
            .AnyAsync(r => r.WorkflowTemplateVersionId == versionId);

        if (hasPinnedRequests)
            return (false, "This version already has requests pinned to it. Create a new version before modifying steps.");

        var stepName = step.Name;
        var versionNumber = step.WorkflowTemplateVersion.VersionNumber;

        _db.WorkflowStepDefinitions.Remove(step);

        // Re-number remaining steps 1..N
        var remaining = step.WorkflowTemplateVersion.Steps
            .Where(s => s.Id != step.Id)
            .OrderBy(s => s.Order)
            .ToList();

        var order = 1;
        foreach (var s in remaining)
            s.Order = order++;

        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            nameof(WorkflowStepDefinition),
            stepId.ToString(),
            "WorkflowStepDeleted",
            $"Step '{stepName}' deleted from template version {versionNumber}; remaining steps renumbered.",
            performedByUserId);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> MoveAsync(int stepId, bool moveUp, string? performedByUserId)
    {
        var step = await _db.WorkflowStepDefinitions
            .Include(s => s.WorkflowTemplateVersion)
                .ThenInclude(v => v.Steps)
            .FirstOrDefaultAsync(s => s.Id == stepId);

        if (step is null)
            return (false, "Step not found.");

        var hasPinnedRequests = await _db.WorkflowRequests
            .AnyAsync(r => r.WorkflowTemplateVersionId == step.WorkflowTemplateVersionId);

        if (hasPinnedRequests)
            return (false, "This version already has requests pinned to it. Create a new version before modifying steps.");

        var siblings = step.WorkflowTemplateVersion.Steps.OrderBy(s => s.Order).ToList();

        if (moveUp)
        {
            var previous = siblings.FirstOrDefault(s => s.Order < step.Order);
            if (previous is null)
                return (false, "Step is already at the top.");

            var tmp = step.Order;
            step.Order = previous.Order;
            previous.Order = tmp;
        }
        else
        {
            var next = siblings.FirstOrDefault(s => s.Order > step.Order);
            if (next is null)
                return (false, "Step is already at the bottom.");

            var tmp = step.Order;
            step.Order = next.Order;
            next.Order = tmp;
        }

        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            nameof(WorkflowStepDefinition),
            step.Id.ToString(),
            moveUp ? "WorkflowStepMovedUp" : "WorkflowStepMovedDown",
            $"Step '{step.Name}' reordered.",
            performedByUserId);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> PublishCurrentVersionAsync(int templateId, string? performedByUserId)
    {
        var version = await _db.WorkflowTemplateVersions
            .Include(v => v.Steps)
            .Where(v => v.WorkflowTemplateId == templateId && v.IsCurrent)
            .OrderByDescending(v => v.VersionNumber)
            .FirstOrDefaultAsync();

        if (version is null)
            return (false, "No current version found.");

        if (!version.Steps.Any())
            return (false, "Cannot publish a version that has no steps.");

        version.IsPublished = true;
        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            nameof(WorkflowTemplateVersion),
            version.Id.ToString(),
            "WorkflowVersionPublished",
            $"Template version {version.VersionNumber} published with {version.Steps.Count} steps.",
            performedByUserId);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> CreateNewVersionAsync(int templateId, string? performedByUserId)
    {
        var template = await _db.WorkflowTemplates
            .Include(t => t.Versions)
            .FirstOrDefaultAsync(t => t.Id == templateId);

        if (template is null)
            return (false, "Workflow template not found.");

        var current = template.Versions
            .OrderByDescending(v => v.VersionNumber)
            .FirstOrDefault();

        var highest = current?.VersionNumber ?? 0;

        // Copy previous steps
        var previousSteps = current is null
            ? new List<WorkflowStepDefinition>()
            : await _db.WorkflowStepDefinitions
                .AsNoTracking()
                .Where(s => s.WorkflowTemplateVersionId == current.Id)
                .OrderBy(s => s.Order)
                .ToListAsync();

        foreach (var v in template.Versions)
            v.IsCurrent = false;

        var newVersion = new WorkflowTemplateVersion
        {
            WorkflowTemplateId = template.Id,
            VersionNumber = highest + 1,
            IsCurrent = true,
            IsPublished = false,
            CreatedAtUtc = DateTime.UtcNow
        };

        foreach (var s in previousSteps)
        {
            newVersion.Steps.Add(new WorkflowStepDefinition
            {
                Name = s.Name,
                Order = s.Order,
                StepType = s.StepType,
                AssignedRole = s.AssignedRole,
                AssignedUserId = s.AssignedUserId,
                Instructions = s.Instructions,
                DueInDays = s.DueInDays,
                RequiresComment = s.RequiresComment
            });
        }

        _db.WorkflowTemplateVersions.Add(newVersion);
        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            nameof(WorkflowTemplateVersion),
            newVersion.Id.ToString(),
            "WorkflowVersionCreated",
            $"Template '{template.Name}' created new version {newVersion.VersionNumber} with {newVersion.Steps.Count} copied steps.",
            performedByUserId);

        return (true, null);
    }

    private static string? NormalizeAssignedRole(string? role, StepType stepType)
    {
        if (stepType != StepType.Approval)
            return null;

        return string.IsNullOrWhiteSpace(role) ? null : role.Trim();
    }

    private static string? NormalizeAssignedUser(string? userId, StepType stepType)
    {
        if (stepType == StepType.Completion)
            return null;

        return string.IsNullOrWhiteSpace(userId) ? null : userId.Trim();
    }

    private async Task PopulateDropdownsAsync(StepFormViewModel model)
    {
        model.AvailableRoles = Roles.All.ToList();

        var users = await _db.Users
            .AsNoTracking()
            .Where(u => u.IsActive)
            .OrderBy(u => u.FullName)
            .Select(u => new { u.Id, u.FullName })
            .ToListAsync();

        model.AvailableUsers = users.Select(u => (u.Id, u.FullName)).ToList();
    }
}