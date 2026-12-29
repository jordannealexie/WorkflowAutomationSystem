using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.Departments;
using WorkflowAutomationSystem.ViewModels.Shared;

namespace WorkflowAutomationSystem.Services;

public class DepartmentService : IDepartmentService
{
    private readonly ApplicationDbContext _db;
    private readonly IAuditService _audit;

    public DepartmentService(ApplicationDbContext db, IAuditService audit)
    {
        _db = db;
        _audit = audit;
    }

    public async Task<PagedResult<DepartmentListItemViewModel>> GetPagedAsync(string? search, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Departments.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(d => d.Name.Contains(term)
                                  || (d.Description != null && d.Description.Contains(term)));
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderBy(d => d.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new DepartmentListItemViewModel
            {
                Id = d.Id,
                Name = d.Name,
                Description = d.Description,
                IsActive = d.IsActive,
                UserCount = d.Users.Count,
                CreatedAtUtc = d.CreatedAtUtc
            })
            .ToListAsync();

        return PagedResult<DepartmentListItemViewModel>.Create(items, total, page, pageSize);
    }

    public async Task<List<DepartmentListItemViewModel>> GetAllAsync()
    {
        return await _db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentListItemViewModel
            {
                Id = d.Id,
                Name = d.Name,
                Description = d.Description,
                IsActive = d.IsActive,
                UserCount = d.Users.Count,
                CreatedAtUtc = d.CreatedAtUtc
            })
            .ToListAsync();
    }

    public async Task<DepartmentFormViewModel?> GetForEditAsync(int id)
    {
        return await _db.Departments
            .AsNoTracking()
            .Where(d => d.Id == id)
            .Select(d => new DepartmentFormViewModel
            {
                Id = d.Id,
                Name = d.Name,
                Description = d.Description,
                IsActive = d.IsActive
            })
            .FirstOrDefaultAsync();
    }

    public async Task<(bool Success, string? Error, int Id)> CreateAsync(DepartmentFormViewModel model, string? performedByUserId)
    {
        var name = model.Name.Trim();

        var exists = await _db.Departments.AnyAsync(d => d.Name == name);
        if (exists)
            return (false, "A department with this name already exists.", 0);

        var entity = new Department
        {
            Name = name,
            Description = model.Description?.Trim(),
            IsActive = model.IsActive,
            CreatedAtUtc = DateTime.UtcNow
        };

        _db.Departments.Add(entity);
        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            nameof(Department),
            entity.Id.ToString(),
            "DepartmentCreated",
            $"Department '{entity.Name}' created.",
            performedByUserId);

        return (true, null, entity.Id);
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(DepartmentFormViewModel model, string? performedByUserId)
    {
        var entity = await _db.Departments.FirstOrDefaultAsync(d => d.Id == model.Id);
        if (entity is null)
            return (false, "Department not found.");

        var name = model.Name.Trim();

        var duplicate = await _db.Departments.AnyAsync(d => d.Id != entity.Id && d.Name == name);
        if (duplicate)
            return (false, "Another department with this name already exists.");

        entity.Name = name;
        entity.Description = model.Description?.Trim();
        entity.IsActive = model.IsActive;
        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            nameof(Department),
            entity.Id.ToString(),
            "DepartmentUpdated",
            $"Department '{entity.Name}' updated.",
            performedByUserId);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ToggleActiveAsync(int id, string? performedByUserId)
    {
        var entity = await _db.Departments.FirstOrDefaultAsync(d => d.Id == id);
        if (entity is null)
            return (false, "Department not found.");

        entity.IsActive = !entity.IsActive;
        await _db.SaveChangesAsync();

        await _audit.LogAsync(
            nameof(Department),
            entity.Id.ToString(),
            entity.IsActive ? "DepartmentActivated" : "DepartmentDeactivated",
            $"Department '{entity.Name}' is now {(entity.IsActive ? "active" : "inactive")}.",
            performedByUserId);

        return (true, null);
    }
}