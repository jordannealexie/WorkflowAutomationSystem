using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WorkflowAutomationSystem.Authorization;
using WorkflowAutomationSystem.Models;

namespace WorkflowAutomationSystem.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Apply migrations automatically in development.
        await db.Database.MigrateAsync();

        // ---------------- ROLES ----------------
        foreach (var roleName in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // ---------------- DEPARTMENTS (DEV SEED) ----------------
        if (!await db.Departments.AnyAsync())
        {
            db.Departments.AddRange(
                new Department { Name = "IT Department", Description = "Information Technology" },
                new Department { Name = "Human Resources", Description = "HR" },
                new Department { Name = "Finance", Description = "Finance and Accounting" },
                new Department { Name = "Administration", Description = "General Administration" }
            );
            await db.SaveChangesAsync();
        }

        // ---------------- DEV SEED USERS ----------------
        // Clearly marked: development-only seed accounts for testing each role.
        var itDept = await db.Departments.FirstOrDefaultAsync(d => d.Name == "IT Department");

        await EnsureUserAsync(userManager, "admin@flowforge.local", "System Administrator", "Administrator", "Admin@12345", itDept?.Id);
        await EnsureUserAsync(userManager, "manager@flowforge.local", "Department Manager", "Manager", "Manager@12345", itDept?.Id);
        await EnsureUserAsync(userManager, "employee@flowforge.local", "Sample Employee", "Employee", "Employee@12345", itDept?.Id);
        await EnsureUserAsync(userManager, "itstaff@flowforge.local", "IT Support Staff", "IT Staff", "ITStaff@12345", itDept?.Id);
    }

    private static async Task EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string fullName,
        string role,
        string password,
        int? departmentId)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is not null)
            return;

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow,
            DepartmentId = departmentId
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
            return;

        await userManager.AddToRoleAsync(user, role);
    }
}