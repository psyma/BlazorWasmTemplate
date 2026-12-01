using BlazorWasmTemplate.DbContext;
using BlazorWasmTemplate.Models.Auth;
using BlazorWasmTemplate.Models.Common;
using BlazorWasmTemplate.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BlazorWasmTemplate;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var factory = provider.GetRequiredService<IDbContextFactory<AppDbContext>>();
        await using var context = await factory.CreateDbContextAsync();
         
        if (await context.DataSeedStates.AnyAsync()) return;

        await context.Database.MigrateAsync();

        var adminCredential = provider.GetRequiredService<IOptions<AdminCredential>>().Value;
        var roleArray = provider.GetRequiredService<IOptions<RoleArray>>().Value;

        var passwordHasher = new PasswordHasher<AppUser>();

        var adminUser = new AppUser
        {
            Id = adminCredential.Id,
            UserName = adminCredential.Email,
            DisplayName = "Administrator",
            NormalizedUserName = adminCredential.Email.ToUpperInvariant(),
            Email = adminCredential.Email,
            NormalizedEmail = adminCredential.Email.ToUpperInvariant(),
            SecurityStamp = Guid.CreateVersion7().ToString("N").ToUpperInvariant(),
            EmailConfirmed = true
        };
        
        adminUser.PasswordHash = passwordHasher.HashPassword(adminUser, adminCredential.Password);
        
        var adminIdentityUserRole = new IdentityUserRole<Guid>
        {
            UserId = adminUser.Id,
            RoleId = adminCredential.RoleId
        };

        await context.Database.OpenConnectionAsync();
        try
        {
            await context.Users.AddAsync(adminUser);
            await context.Roles.AddRangeAsync(roleArray.Roles);
            await context.UserRoles.AddAsync(adminIdentityUserRole);
            await context.DataSeedStates.AddAsync(new DataSeedState { CreatedAt = DateTime.UtcNow });
        
            await context.SaveChangesAsync();
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }
    }
}