using ECommerce.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Api.Data;

public static class AdminUserSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

        var email = configuration["Admin:Email"]?.Trim();
        var password = configuration["Admin:Password"];
        var fullName = configuration["Admin:FullName"]?.Trim();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        var normalizedEmail = email.ToUpperInvariant();
        var existingUser = await context.Users
            .SingleOrDefaultAsync(user => user.NormalizedEmail == normalizedEmail);

        if (existingUser is not null)
        {
            return;
        }

        var admin = new User
        {
            FullName = string.IsNullOrWhiteSpace(fullName) ? "Administrator" : fullName,
            Email = email,
            NormalizedEmail = normalizedEmail,
            Role = UserRole.Admin,
            CreatedAt = DateTime.UtcNow
        };

        admin.PasswordHash = passwordHasher.HashPassword(admin, password);
        context.Users.Add(admin);
        await context.SaveChangesAsync();
    }
}
