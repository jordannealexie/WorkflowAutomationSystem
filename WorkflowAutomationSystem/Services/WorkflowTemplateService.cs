using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.Repositories;
using WorkflowAutomationSystem.ViewModels.Shared;
using WorkflowAutomationSystem.ViewModels.Templates;

namespace WorkflowAutomationSystem.Services;

public class WorkflowTemplateService : IWorkflowTemplateService
{
    private readonly ApplicationDbContext _db;
    private readonly IWorkflowTemplateRepository _repository;
    private readonly IAuditService _audit;

    public WorkflowTemplateService(
        ApplicationDbContext db,
        IWorkflowTemplateRepository repository,
        IAuditService audit)
    {
        _db = db;
        _repository = repository;
        _audit = audit;
    }

    public async Task<PagedResult<WorkflowTemplateListItemViewModel>> GetPagedAsync(
        string? search, string? category, int? departmentId, bool? isActive,
        int page, int pageSize)
    {
        return await _repository.GetPagedAsync(search, category, departmentId, isActive, page, pageSize);
    }

    public async Task<WorkflowTemplateDetailsViewModel?> GetDetailsAsync(int templateId)
    {
        var template = await _repository.GetWithVersionsAndStepsAsync(templateId);
        if (template is null)
            return null;

        return new WorkflowTemplateDetailsViewModel
        {
            Id = template.Id,
            Name = template.Name,
            Description = template.Description,
            Category = template.Category,
            DepartmentName = template.Department?.Name,
            IsActive = template.IsActive,
            CreatedAtUtc = template.CreatedAtUtc,
            UpdatedAtUtc = template.UpdatedAtUtc,
            Versions = template.Versions
                .OrderByDescending(v => v.VersionNumber)
                .Select(v => new WorkflowTemplateVersionViewModel
                {
                    Id = v.Id,
                    VersionNumber = v.VersionNumber,
                    IsCurrent = v.IsCurrent,
                    IsPublished = v.IsPublished,
                    CreatedAtUtc = v.CreatedAtUtc,
                    Steps = v.Steps
                        .OrderBy(s => s.Order)
                        .Select(s => new WorkflowTemplateStepViewModel
                        {
                            Id = s.Id,
                            Name = s.Name,
                            Order = s.Order,
                            StepType = s.StepType.ToString(),
                            AssignedRole = s.AssignedRole,
                            AssignedUserName = s.AssignedUser?.FullName,
                            Instructions = s.Instructions,
                            DueInDays = s.DueInDays,
                            RequiresComment = s.RequiresComment
                        })
                        .ToList()
                })
                .ToList()
        };
    }

    public async Task<WorkflowTemplateFormViewModel?> GetForEditAsync(int templateId)
    {
        var template = await _repository.GetByIdAsync(templateId);
        if (template is null)
            return null;

        var currentVersion = template.Versions
            .OrderByDescending(v => v.VersionNumber)
            .FirstOrDefault();

        return new WorkflowTemplateFormViewModel
        {
            Id = template.Id,
            Name = template.Name,
            Description = template.Description,
            Category = template.Category,
            DepartmentId = template.DepartmentId,
            IsActive = template.IsActive,
            CurrentVersionNumber = currentVersion?.VersionNumber ?? 1,
            VersionCount = template.Versions.Count
        };
    }

    public async Task<(bool Success, string? Error, int TemplateId)> CreateAsync(
        WorkflowTemplateFormViewModel model, string? performedByUserId)
    {
        var name = model.Name.Trim();

        var exists = await _db.WorkflowTemplates.AnyAsync(t => t.Name == name);
        if (exists)
            return (false, "A workflow template with this name already exists.", 0);

        var template = new WorkflowTemplate
        {
            Name = name,
            Description = model.Description?.Trim(),
            Category = model.Category?.Trim(),
            DepartmentId = model.DepartmentId,
            IsActive = model.IsActive,
            CreatedAtUtc = DateTime.UtcNow
        };

        // Every template starts with version 1 so requests can always pin a version.
        template.Versions.Add(new WorkflowTemplateVersion
        {
            VersionNumber = 1,
            IsCurrent = true,
            IsPublished = false,
            CreatedAtUtc = DateTime.UtcNow
        });

        _db.WorkflowTemplates.Add(template);
        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            nameof(WorkflowTemplate),
            template.Id.ToString(),
            "WorkflowTemplateCreated",
            $"Template '{template.Name}' created with version 1.",
            performedByUserId);

        return (true, null, template.Id);
    }

    public async Task<(bool Success, string? Error)> UpdateTemplateAsync(
        WorkflowTemplateFormViewModel model, bool createNewVersion, string? performedByUserId)
    {
        var template = await _db.WorkflowTemplates
            .Include(t => t.Versions)
            .FirstOrDefaultAsync(t => t.Id == model.Id);

        if (template is null)
            return (false, "Workflow template not found.");

        var name = model.Name.Trim();
        var duplicate = await _db.WorkflowTemplates.AnyAsync(t => t.Id != template.Id && t.Name == name);
        if (duplicate)
            return (false, "Another workflow template with this name already exists.");

        template.Name = name;
        template.Description = model.Description?.Trim();
        template.Category = model.Category?.Trim();
        template.DepartmentId = model.DepartmentId;
        template.IsActive = model.IsActive;
        template.UpdatedAtUtc = DateTime.UtcNow;

        if (createNewVersion)
        {
            // Versioning rule: create a new current version instead of mutating an existing one.
            // Requests always pin WorkflowTemplateVersionId, so active requests remain unchanged.
            var highest = template.Versions.Any()
                ? template.Versions.Max(v => v.VersionNumber)
                : 0;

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

            // Copy step definitions from previous current version if it exists.
            var previousCurrent = template.Versions
                .OrderByDescending(v => v.VersionNumber)
                .FirstOrDefault(v => !v.IsCurrent);

            if (previousCurrent is not null)
            {
                var previousSteps = await _db.WorkflowStepDefinitions
                    .AsNoTracking()
                    .Where(s => s.WorkflowTemplateVersionId == previousCurrent.Id)
                    .OrderBy(s => s.Order)
                    .ToListAsync();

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
            }

            _db.WorkflowTemplateVersions.Add(newVersion);
        }

        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            nameof(WorkflowTemplate),
            template.Id.ToString(),
            createNewVersion ? "WorkflowTemplateVersionCreated" : "WorkflowTemplateUpdated",
            $"Template '{template.Name}' updated{(createNewVersion ? " with a new version" : string.Empty)}.",
            performedByUserId);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ToggleActiveAsync(int templateId, string? performedByUserId)
    {
        var template = await _db.WorkflowTemplates.FirstOrDefaultAsync(t => t.Id == templateId);
        if (template is null)
            return (false, "Workflow template not found.");

        template.IsActive = !template.IsActive;
        template.UpdatedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            nameof(WorkflowTemplate),
            template.Id.ToString(),
            template.IsActive ? "WorkflowTemplateActivated" : "WorkflowTemplateDeactivated",
            $"Template '{template.Name}' is now {(template.IsActive ? "active" : "inactive")}.",
            performedByUserId);

        return (true, null);
    }

    public async Task<List<string>> GetCategoriesAsync()
    {
        return await _repository.GetDistinctCategoriesAsync();
    }
}