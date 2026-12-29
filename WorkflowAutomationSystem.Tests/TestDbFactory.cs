using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkflowAutomationSystem.Data;
using WorkflowAutomationSystem.Models;

namespace WorkflowAutomationSystem.Tests;

public sealed class TestDbFactory : IDisposable
{
    private readonly string _databaseName = $"FlowForgeTest_{Guid.NewGuid():N}";

    public ApplicationDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(_databaseName).ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .EnableSensitiveDataLogging()
            .Options;
        return new ApplicationDbContext(options);
    }

    public async Task<(ApplicationDbContext Db, UserManager<ApplicationUser> UserManager, RoleManager<IdentityRole> RoleManager)> CreateWithSeedAsync()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<ApplicationDbContext>(o => o.UseInMemoryDatabase(_databaseName).ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)));
        services.AddIdentity<ApplicationUser, IdentityRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        var provider = services.BuildServiceProvider();
        var scope = provider.CreateScope();
        var sp = scope.ServiceProvider;

        var db = sp.GetRequiredService<ApplicationDbContext>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { "Administrator", "Manager", "Employee", "IT Staff" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        await EnsureUserAsync(userManager, "manager@test.local", "Test Manager", "Manager");
        await EnsureUserAsync(userManager, "employee@test.local", "Test Employee", "Employee");
        await EnsureUserAsync(userManager, "itstaff@test.local", "Test IT", "IT Staff");

        return (db, userManager, roleManager);
    }

    private static async Task EnsureUserAsync(UserManager<ApplicationUser> userManager, string email, string fullName, string role)
    {
        if (await userManager.FindByEmailAsync(email) is not null) return;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            IsActive = true
        };

        await userManager.CreateAsync(user, "Test@12345");
        await userManager.AddToRoleAsync(user, role);
    }

    public void Dispose()
    {
        using var db = CreateDbContext();
        db.Database.EnsureDeleted();
    }
}

