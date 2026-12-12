using FleetOps.Data;
using FleetOps.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FleetOps.Security;

public class IdentitySeeder
{
    public static async Task SeedRolesAsync(
        RoleManager<IdentityRole> roleManager,
        ILogger logger)
    {
        string[] roles =
        {
            FleetRoles.Admin,
            FleetRoles.FleetManager,
            FleetRoles.Dispatcher,
            FleetRoles.Driver,
            FleetRoles.Customer
        };


        foreach (string role in roles)
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole(role));

            if (!result.Succeeded)
            {
                logger.LogError(
                    "Could not create the {Role} role: {Errors}",
                    role,
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
    }

    public static async Task SeedAdminAsync(
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        ILogger logger)
    {
        string? email = configuration["AdminAccount:Email"];
        string? password = configuration["AdminAccount:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning(
                "AdminAccount:Email and AdminAccount:Password are not set, so no admin account was seeded.");

            return;
        }

        var admin = await userManager.FindByEmailAsync(email);

        if (admin == null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = "Fleet Admin",
                AccountType = AccountType.Staff
            };

            var created = await userManager.CreateAsync(admin, password);

            if (!created.Succeeded)
            {
                logger.LogError(
                    "Could not create the admin account {Email}: {Errors}",
                    email,
                    string.Join(", ", created.Errors.Select(e => e.Description)));

                return;
            }
        }

        if (await userManager.IsInRoleAsync(admin, FleetRoles.Admin))
        {
            return;
        }

        var roleResult = await userManager.AddToRoleAsync(admin, FleetRoles.Admin);

        if (!roleResult.Succeeded)
        {
            logger.LogError(
                "Could not add {Email} to the Admin role: {Errors}",
                email,
                string.Join(", ", roleResult.Errors.Select(e => e.Description)));
        }
    }

    public static async Task SeedAccountTypesAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext db,
        ILogger logger)
    {
        var driverUser = await userManager.FindByEmailAsync("driver@fleetops.local");

        if (driverUser == null)
        {
            driverUser = new ApplicationUser
            {
                UserName = "driver@fleetops.local",
                Email = "driver@fleetops.local",
                EmailConfirmed = true,
                FullName = "Demo Driver",
                AccountType = AccountType.Driver
            };

            var result = await userManager.CreateAsync(driverUser, "Driver123!");

            if (!result.Succeeded)
            {
                logger.LogError(
                    "Could not create the demo driver account: {Errors}",
                    string.Join(", ", result.Errors.Select(e => e.Description)));

                return;
            }
        }

        if (!await userManager.IsInRoleAsync(driverUser, FleetRoles.Driver))
        {
            var roleResult = await userManager.AddToRoleAsync(driverUser, FleetRoles.Driver);

            if (!roleResult.Succeeded)
            {
                logger.LogError(
                    "Could not add the demo driver to the Driver role: {Errors}",
                    string.Join(", ", roleResult.Errors.Select(e => e.Description)));
            }
        }

        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.ApplicationUserId == driverUser.Id);

        if (driver == null)
        {
            driver = new Driver
            {
                ApplicationUserId = driverUser.Id,
                FullName = driverUser.FullName,
                PhoneNumber = "01000000001",
                Email = driverUser.Email,
                LicenseNumber = "DEMO-0001",
                LicenseExpiryDate = DateOnly.FromDateTime(DateTime.UtcNow.AddYears(1)),
                EmploymentStatus = EmploymentStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            db.Drivers.Add(driver);
            await db.SaveChangesAsync();
        }

        if (!await db.DriverShifts.AnyAsync(s => s.DriverId == driver.DriverId))
        {
            db.DriverShifts.Add(new DriverShift
            {
                DriverId = driver.DriverId,
                StartTime = DateTime.Today,
                EndTime = DateTime.Today.AddDays(7),
                Status = ShiftStatus.Scheduled
            });

            await db.SaveChangesAsync();
        }

        var customerUser = await userManager.FindByEmailAsync("customer@fleetops.local");

        if (customerUser == null)
        {
            customerUser = new ApplicationUser
            {
                UserName = "customer@fleetops.local",
                Email = "customer@fleetops.local",
                EmailConfirmed = true,
                FullName = "Demo Customer",
                AccountType = AccountType.Customer
            };

            var result = await userManager.CreateAsync(customerUser, "Customer123!");

            if (!result.Succeeded)
            {
                logger.LogError(
                    "Could not create the demo customer account: {Errors}",
                    string.Join(", ", result.Errors.Select(e => e.Description)));

                return;
            }
        }

        if (!await userManager.IsInRoleAsync(customerUser, FleetRoles.Customer))
        {
            var roleResult = await userManager.AddToRoleAsync(customerUser, FleetRoles.Customer);

            if (!roleResult.Succeeded)
            {
                logger.LogError(
                    "Could not add the demo customer to the Customer role: {Errors}",
                    string.Join(", ", roleResult.Errors.Select(e => e.Description)));
            }
        }

        // Accounts created before Register set the account type kept the default (Staff).
        // Put every role holder back on the type that belongs to the role.
        await FixAccountTypesAsync(userManager, db, logger);

        if (!await db.Customers.AnyAsync(c => c.ApplicationUserId == customerUser.Id))
        {
            db.Customers.Add(new Customer
            {
                FullName = customerUser.FullName,
                PhoneNumber = "01000000002",
                Email = customerUser.Email,
                Address = "Cairo",
                ApplicationUserId = customerUser.Id,
                CreatedAt = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
        }
    }

    /// <summary>
    /// AccountType is stored next to the Identity role. Accounts made before Register set it
    /// are left on the default (Staff) even though they are Customers, so fix them here.
    /// Idempotent: it only writes rows that are wrong.
    /// </summary>
    private static async Task FixAccountTypesAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext db,
        ILogger logger)
    {
        var expected = new[]
        {
            (Role: FleetRoles.Customer, Type: AccountType.Customer),
            (Role: FleetRoles.Driver, Type: AccountType.Driver)
        };

        foreach (var (role, type) in expected)
        {
            var users = await userManager.GetUsersInRoleAsync(role);
            var wrong = users.Where(u => u.AccountType != type).ToList();
            if (wrong.Count == 0) continue;

            foreach (var user in wrong) user.AccountType = type;
            await db.SaveChangesAsync();

            logger.LogInformation(
                "Corrected the account type of {Count} {Role} account(s).", wrong.Count, role);
        }
    }
}

