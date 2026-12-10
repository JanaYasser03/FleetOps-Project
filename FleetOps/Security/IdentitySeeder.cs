using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace FleetOps.Security;

public class IdentitySeeder
{
    public static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager)
    {
        string[] roles =
        {
            FleetRoles.Admin,
            FleetRoles.FleetManager,
            FleetRoles.Dispatcher,
            FleetRoles.Driver,
            FleetOps.Constants.FleetRoles.Customer
        };


        foreach (string role in roles)
        {
            bool roleExists = await roleManager.RoleExistsAsync(role);

            if (!roleExists)
            {
                var result = await roleManager.CreateAsync(new IdentityRole(role));

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }
        }
    }

    public static async Task SeedAdminAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {

        string email = configuration["AdminAccount:Email"]!;
        string password = configuration["AdminAccount:Password"]!;

        var admin = await userManager.FindByEmailAsync(email);

        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(admin, password);

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(admin, FleetRoles.Admin))
        {
            await userManager.AddToRoleAsync(admin, FleetRoles.Admin);
        }
    }

}
