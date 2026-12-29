using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Interfaces;
using WorkflowAutomationSystem.Models;
using WorkflowAutomationSystem.ViewModels.Shared;
using WorkflowAutomationSystem.ViewModels.Users;

namespace WorkflowAutomationSystem.Services;

public class UserService : IUserService
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IAuditService _audit;
    private readonly IEmailSender _emailSender;

    public UserService(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IAuditService audit,
        IEmailSender emailSender)
    {
        _db = db;
        _userManager = userManager;
        _audit = audit;
        _emailSender = emailSender;
    }

    public async Task<PagedResult<UserListItemViewModel>> GetPagedAsync(UserListFilterViewModel filter, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var users = _userManager.Users
            .Include(u => u.Department)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            users = users.Where(u =>
                (u.FullName != null && u.FullName.Contains(term)) ||
                (u.Email != null && u.Email.Contains(term)) ||
                (u.JobTitle != null && u.JobTitle.Contains(term)));
        }

        if (filter.DepartmentId.HasValue)
            users = users.Where(u => u.DepartmentId == filter.DepartmentId);

        if (filter.IsActive.HasValue)
            users = users.Where(u => u.IsActive == filter.IsActive);

        var total = await users.CountAsync();

        var pagedUsers = await users
            .OrderBy(u => u.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var items = new List<UserListItemViewModel>(pagedUsers.Count);

        // Role filter is applied in memory (small page) using UserManager.
        foreach (var u in pagedUsers)
        {
            var roles = await _userManager.GetRolesAsync(u);

            if (!string.IsNullOrWhiteSpace(filter.Role) && !roles.Contains(filter.Role))
                continue;

            items.Add(new UserListItemViewModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                JobTitle = u.JobTitle,
                DepartmentName = u.Department?.Name,
                IsActive = u.IsActive,
                Roles = roles.ToList(),
                CreatedAtUtc = u.CreatedAtUtc
            });
        }

        return PagedResult<UserListItemViewModel>.Create(items, total, page, pageSize);
    }

    public async Task<UserEditViewModel?> GetForEditAsync(string id)
    {
        var user = await _userManager.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user is null)
            return null;

        var roles = await _userManager.GetRolesAsync(user);
        var departments = await _db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .ToListAsync();

        return new UserEditViewModel
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            JobTitle = user.JobTitle,
            DepartmentId = user.DepartmentId,
            IsActive = user.IsActive,
            Roles = roles.ToList(),
            AvailableRoles = (await GetRoleNamesAsync()),
            Departments = departments.Select(d => (d.Id, d.Name)).ToList()
        };
    }

    public async Task<(bool Success, string? Error)> UpdateAsync(UserEditViewModel model, string? performedByUserId)
    {
        var user = await _userManager.FindByIdAsync(model.Id);
        if (user is null)
            return (false, "User not found.");

        user.FullName = model.FullName.Trim();
        user.JobTitle = model.JobTitle?.Trim();
        user.DepartmentId = model.DepartmentId;
        user.IsActive = model.IsActive;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
            return (false, string.Join("; ", updateResult.Errors.Select(e => e.Description)));

        // Sync roles carefully: do not allow removing the last Administrator's Administrator role
        var currentRoles = await _userManager.GetRolesAsync(user);
        var desiredRoles = model.Roles ?? new List<string>();

        var toRemove = currentRoles.Except(desiredRoles).ToList();
        var toAdd = desiredRoles.Except(currentRoles).ToList();

        if (toRemove.Contains("Administrator"))
        {
            var admins = await _userManager.GetUsersInRoleAsync("Administrator");
            if (admins.Count <= 1)
                return (false, "Cannot remove Administrator role from the last Administrator.");
        }

        if (toRemove.Count > 0)
            await _userManager.RemoveFromRolesAsync(user, toRemove);

        if (toAdd.Count > 0)
            await _userManager.AddToRolesAsync(user, toAdd);

        await _audit.LogAsync(
            nameof(ApplicationUser),
            user.Id,
            "UserUpdated",
            $"User '{user.Email}' updated. Roles: {string.Join(", ", desiredRoles)}; Active: {user.IsActive}.",
            performedByUserId);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> ToggleActiveAsync(string id, string? performedByUserId)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
            return (false, "User not found.");

        user.IsActive = !user.IsActive;
        await _userManager.UpdateAsync(user);

        await _audit.LogAsync(
            nameof(ApplicationUser),
            user.Id,
            user.IsActive ? "UserActivated" : "UserDeactivated",
            $"User '{user.Email}' is now {(user.IsActive ? "active" : "inactive")}.",
            performedByUserId);

        return (true, null);
    }

    public async Task<(bool Success, string? Error)> SendPasswordResetLinkAsync(
        string id, string? performedByUserId, Func<string, string, string> buildResetUrl)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
            return (false, "User not found.");

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var resetUrl = buildResetUrl(user.Email ?? string.Empty, token);

        await _emailSender.SendAsync(
            user.Email ?? string.Empty,
            "Reset your FlowForge password",
            $"An administrator requested a password reset. Reset link: <a href=\"{resetUrl}\">Reset Password</a>");

        await _audit.LogAsync(
            nameof(ApplicationUser),
            user.Id,
            "PasswordResetRequested",
            $"Password reset link generated for '{user.Email}'.",
            performedByUserId);

        return (true, null);
    }

    public async Task<List<string>> GetRoleNamesAsync()
    {
        return await _db.Roles
            .AsNoTracking()
            .Select(r => r.Name!)
            .OrderBy(n => n)
            .ToListAsync();
    }
}