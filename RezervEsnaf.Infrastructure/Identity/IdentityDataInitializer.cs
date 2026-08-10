using Microsoft.AspNetCore.Identity;
using RezervEsnaf.Domain.Constants;
using RezervEsnaf.Domain.Entities;

namespace RezervEsnaf.Infrastructure.Identity;

public static class IdentityDataInitializer
{
    public static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        string[] roleNames =
        {
            AppRoles.User,
            AppRoles.Admin,
            AppRoles.SuperAdmin
        };

        foreach (var roleName in roleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new IdentityRole(roleName));

                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(error => error.Description));
                    throw new InvalidOperationException(
                        $"'{roleName}' rolü oluşturulamadı: {errors}");
                }
            }
        }
    }

    public static async Task SeedSuperAdminAsync(
        UserManager<AppUser> userManager,
        string username,
        string password)
    {
        var user = await userManager.FindByNameAsync(username);

        if (user is null)
        {
            user = new AppUser
            {
                UserName = username,
                Email = $"{username}@local.invalid",
                FirstName = "Super",
                LastName = "Admin",
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(user, password);

            if (!createResult.Succeeded)
            {
                var errors = string.Join(", ", createResult.Errors.Select(error => error.Description));
                throw new InvalidOperationException(
                    $"İlk Super Admin hesabı oluşturulamadı: {errors}");
            }
        }

        if (!await userManager.IsInRoleAsync(user, AppRoles.SuperAdmin))
        {
            var roleResult = await userManager.AddToRoleAsync(user, AppRoles.SuperAdmin);

            if (!roleResult.Succeeded)
            {
                var errors = string.Join(", ", roleResult.Errors.Select(error => error.Description));
                throw new InvalidOperationException(
                    $"Super Admin rolü kullanıcıya atanamadı: {errors}");
            }
        }
    }
}
