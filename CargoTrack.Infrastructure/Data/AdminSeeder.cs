
using CargoTrack.Application.Interfaces;
using CargoTrack.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CargoTrack.Infrastructure.Data;

public static class AdminSeeder
{
    public static async Task SeedAsync(AppDbContext context, IPasswordHasher passwordHasher, string email, string password)
    {
        if (await context.Users.AnyAsync(u => u.Role == UserRole.Admin))
            return;

        var admin = new User
        {
            Email = email.Trim().ToLowerInvariant(),
            Role = UserRole.Admin
        };

        admin.PasswordHash = passwordHasher.Hash(admin, password);

        context.Users.Add(admin);
        await context.SaveChangesAsync();


    }
}