using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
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
            FleetRoles.Customer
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
                EmailConfirmed = true,
                FullName = "Fleet Admin",
                AccountType = AccountType.Staff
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

    /// <summary>
    /// Creates one Driver login and one Customer login, each linked to a row in the
    /// Drivers / Customers table, so both account types can be signed in and demoed.
    /// Safe to run on every start: it only adds what is missing.
    /// Passwords are demo passwords; remove these accounts before a real deployment.
    /// </summary>
    public static async Task SeedAccountTypesAsync(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext db)
    {
        // ----- Driver account -----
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
                throw new InvalidOperationException(
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(driverUser, FleetRoles.Driver))
        {
            await userManager.AddToRoleAsync(driverUser, FleetRoles.Driver);
        }

        var driver = await db.Drivers.FirstOrDefaultAsync(d => d.UserId == driverUser.Id);

        if (driver == null)
        {
            driver = new Driver
            {
                UserId = driverUser.Id,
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

        // A shift covering the next seven days, so the driver shows up as available
        // when a dispatcher opens the Assign page during a demo.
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

        // ----- Customer account -----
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
                throw new InvalidOperationException(
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(customerUser, FleetRoles.Customer))
        {
            await userManager.AddToRoleAsync(customerUser, FleetRoles.Customer);
        }

        if (!await db.Customers.AnyAsync(c => c.UserId == customerUser.Id))
        {
            db.Customers.Add(new Customer
            {
                FullName = customerUser.FullName,
                PhoneNumber = "01000000002",
                Email = customerUser.Email,
                Address = "Cairo",
                UserId = customerUser.Id,
                CreatedAt = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
        }
    }
}
