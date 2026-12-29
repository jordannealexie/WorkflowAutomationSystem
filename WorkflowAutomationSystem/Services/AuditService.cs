using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.AuditLogs;
using WorkflowAutomationSystem.ViewModels.Shared;

namespace WorkflowAutomationSystem.Services;

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _db;

    public AuditService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task LogAsync(
        string entityName,
        string entityId,
        string action,
        string? details = null,
        string? performedByUserId = null)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            EntityName = entityName,
            EntityId = entityId,
            Action = action,
            Details = details,
            PerformedByUserId = performedByUserId,
            TimestampUtc = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }

    public async Task<PagedResult<AuditLogListItemViewModel>> GetPagedAsync(
        AuditLogFilterViewModel filter, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.AuditLogs
            .Include(a => a.PerformedByUser)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(a =>
                (a.Details != null && a.Details.Contains(term)) ||
                a.Action.Contains(term) ||
                a.EntityName.Contains(term) ||
                a.EntityId.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(filter.EntityName))
            query = query.Where(a => a.EntityName == filter.EntityName);

        if (!string.IsNullOrWhiteSpace(filter.Action))
            query = query.Where(a => a.Action == filter.Action);

        if (filter.FromUtc.HasValue)
            query = query.Where(a => a.TimestampUtc >= filter.FromUtc.Value);

        if (filter.ToUtc.HasValue)
            query = query.Where(a => a.TimestampUtc <= filter.ToUtc.Value);

        if (!string.IsNullOrWhiteSpace(filter.PerformedByUserId))
            query = query.Where(a => a.PerformedByUserId == filter.PerformedByUserId);

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(a => a.TimestampUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new AuditLogListItemViewModel
            {
                Id = a.Id,
                EntityName = a.EntityName,
                EntityId = a.EntityId,
                Action = a.Action,
                Details = a.Details,
                PerformedByName = a.PerformedByUser != null ? a.PerformedByUser.FullName : null,
                PerformedByEmail = a.PerformedByUser != null ? a.PerformedByUser.Email : null,
                TimestampUtc = a.TimestampUtc
            })
            .ToListAsync();

        return PagedResult<AuditLogListItemViewModel>.Create(items, total, page, pageSize);
    }

    public async Task<AuditLogDetailsViewModel?> GetByIdAsync(int id)
    {
        return await _db.AuditLogs
            .Include(a => a.PerformedByUser)
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(a => new AuditLogDetailsViewModel
            {
                Id = a.Id,
                EntityName = a.EntityName,
                EntityId = a.EntityId,
                Action = a.Action,
                Details = a.Details,
                PerformedByUserId = a.PerformedByUserId,
                PerformedByName = a.PerformedByUser != null ? a.PerformedByUser.FullName : null,
                PerformedByEmail = a.PerformedByUser != null ? a.PerformedByUser.Email : null,
                TimestampUtc = a.TimestampUtc
            })
            .FirstOrDefaultAsync();
    }

    public async Task<List<string>> GetDistinctEntityNamesAsync()
    {
        return await _db.AuditLogs
            .AsNoTracking()
            .Select(a => a.EntityName)
            .Distinct()
            .OrderBy(n => n)
            .ToListAsync();
    }

    public async Task<List<string>> GetDistinctActionsAsync()
    {
        return await _db.AuditLogs
            .AsNoTracking()
            .Select(a => a.Action)
            .Distinct()
            .OrderBy(a => a)
            .ToListAsync();
    }
}
