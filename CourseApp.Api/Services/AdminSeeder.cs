using CourseApp.Api.Data;
using CourseApp.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace CourseApp.Api.Services;

/// <summary>Creates the built-in Admin account from configuration if it does not exist yet.</summary>
public static class AdminSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration configuration)
    {
        var email = configuration["Admin:Email"]?.Trim().ToLowerInvariant();
        var password = configuration["Admin:Password"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password)) return;

        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        if (await users.GetByEmailAsync(email) is not null) return;

        var admin = new User
        {
            Name = "Administrator",
            DateOfBirth = new DateTime(2000, 1, 1),
            Designation = Roles.Admin,
            Email = email
        };
        admin.PasswordHash = hasher.HashPassword(admin, password);
        await users.CreateAsync(admin);
    }
}
