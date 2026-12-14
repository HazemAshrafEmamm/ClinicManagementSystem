using ClinicManagementSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

        // 1. Seed Roles (idempotent)
        string[] roles = ["Admin", "Receptionist", "Patient", "Doctor"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. Seed Default Admin
        await EnsureUserWithRoleAsync(userManager, "admin@clinic.com", "Admin123!", "Admin");

        // 3. Seed Default Receptionist & Profile
        var receptionUser = await EnsureUserWithRoleAsync(userManager, "reception@clinic.com", "Reception123!", "Receptionist");
        if (receptionUser != null && !await context.Receptionists.AnyAsync(r => r.Email == "reception@clinic.com"))
        {
            context.Receptionists.Add(new Receptionist
            {
                FullName = "هادي محمد",
                Phone = "01017735270",
                Email = "reception@clinic.com",
                UserId = receptionUser.Id
            });
            await context.SaveChangesAsync();
        }

        // 4. Seed Default Doctor Identity User
        await EnsureUserWithRoleAsync(userManager, "ahmed@clinic.com", "Doctor123!", "Doctor");

        // 5. Seed Initial Specialties (idempotent)
        if (!await context.Specialties.AnyAsync())
        {
            context.Specialties.AddRange(
                new Specialty { Name = "باطنة" },
                new Specialty { Name = "أسنان" },
                new Specialty { Name = "أطفال" }
            );
            await context.SaveChangesAsync();
        }
    }

    private static async Task<IdentityUser?> EnsureUserWithRoleAsync(
        UserManager<IdentityUser> userManager,
        string email,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                return null;
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }

        return user;
    }
}
