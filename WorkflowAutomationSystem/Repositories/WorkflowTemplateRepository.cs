using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.Shared;
using WorkflowAutomationSystem.ViewModels.Templates;

namespace WorkflowAutomationSystem.Repositories;

public class WorkflowTemplateRepository : IWorkflowTemplateRepository
{
    private readonly ApplicationDbContext _db;

    public WorkflowTemplateRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResult<WorkflowTemplateListItemViewModel>> GetPagedAsync(
        string? search, string? category, int? departmentId, bool? isActive,
        int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.WorkflowTemplates
            .Include(t => t.Department)
            .Include(t => t.Versions)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(t =>
                t.Name.Contains(term) ||
                (t.Description != null && t.Description.Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(category))
            query = query.Where(t => t.Category == category);

        if (departmentId.HasValue)
            query = query.Where(t => t.DepartmentId == departmentId);

        if (isActive.HasValue)
            query = query.Where(t => t.IsActive == isActive);

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(t => t.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new WorkflowTemplateListItemViewModel
            {
                Id = t.Id,
                Name = t.Name,
                Description = t.Description,
                Category = t.Category,
                DepartmentName = t.Department != null ? t.Department.Name : null,
                IsActive = t.IsActive,
                VersionCount = t.Versions.Count,
                CurrentVersionNumber = t.Versions
                    .Where(v => v.IsCurrent)
                    .Select(v => (int?)v.VersionNumber)
                    .FirstOrDefault(),
                StepCount = t.Versions
                    .Where(v => v.IsCurrent)
                    .Select(v => v.Steps.Count)
                    .FirstOrDefault(),
                CreatedAtUtc = t.CreatedAtUtc,
                UpdatedAtUtc = t.UpdatedAtUtc
            })
            .ToListAsync();

        return PagedResult<WorkflowTemplateListItemViewModel>.Create(items, total, page, pageSize);
    }

    public async Task<WorkflowTemplate?> GetWithVersionsAndStepsAsync(int templateId)
    {
        return await _db.WorkflowTemplates
            .Include(t => t.Department)
            .Include(t => t.Versions)
                .ThenInclude(v => v.Steps)
                    .ThenInclude(s => s.AssignedUser)
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == templateId);
    }

    public async Task<WorkflowTemplateVersion?> GetCurrentVersionWithStepsAsync(int templateId)
    {
        return await _db.WorkflowTemplateVersions
            .Include(v => v.Steps)
                .ThenInclude(s => s.AssignedUser)
            .AsNoTracking()
            .Where(v => v.WorkflowTemplateId == templateId && v.IsCurrent)
            .OrderByDescending(v => v.VersionNumber)
            .FirstOrDefaultAsync();
    }

    public async Task<WorkflowTemplate?> GetByIdAsync(int templateId)
    {
        return await _db.WorkflowTemplates
            .Include(t => t.Department)
            .Include(t => t.Versions)
            .FirstOrDefaultAsync(t => t.Id == templateId);
    }

    public async Task<List<string>> GetDistinctCategoriesAsync()
    {
        return await _db.WorkflowTemplates
            .AsNoTracking()
            .Where(t => !string.IsNullOrEmpty(t.Category))
            .Select(t => t.Category!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
    }

    public async Task<List<WorkflowTemplateVersion>> GetVersionsAsync(int templateId)
    {
        return await _db.WorkflowTemplateVersions
            .Include(v => v.Steps)
                .ThenInclude(s => s.AssignedUser)
            .AsNoTracking()
            .Where(v => v.WorkflowTemplateId == templateId)
            .OrderByDescending(v => v.VersionNumber)
            .ToListAsync();
    }
}