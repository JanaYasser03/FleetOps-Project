using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Accounts;

public class EmployeeService : IEmployeeService
{
    private static readonly string[] AllowedRoles =
    {
        FleetRoles.FleetManager,
        FleetRoles.Dispatcher,
        FleetRoles.Driver,
        FleetRoles.Customer
    };

    private readonly UserManager<ApplicationUser> _users;
    private readonly RoleManager<IdentityRole> _roles;
    private readonly ApplicationDbContext _db;

    public EmployeeService(
        UserManager<ApplicationUser> users,
        RoleManager<IdentityRole> roles,
        ApplicationDbContext db)
    {
        _users = users;
        _roles = roles;
        _db = db;
    }

    public async Task<EmployeeCreationResult> CreateAsync(CreateEmployeeViewModel model)
    {
        if (!AllowedRoles.Contains(model.SelectedRole))
            return Fail("Invalid role selected.");

        if (!await _roles.RoleExistsAsync(model.SelectedRole))
            return Fail("The selected role does not exist.");

        var isDriver = model.SelectedRole == FleetRoles.Driver;
        var isCustomer = model.SelectedRole == FleetRoles.Customer;
        var license = model.LicenseNumber?.Trim();

        if (isDriver && !string.IsNullOrWhiteSpace(license) &&
            await _db.Drivers.AnyAsync(d => d.LicenseNumber == license))
        {
            return Fail("A driver with this licence number already exists.");
        }

        var accountType = model.SelectedRole switch
        {
            FleetRoles.Driver => AccountType.Driver,
            FleetRoles.Customer => AccountType.Customer,
            _ => AccountType.Staff
        };

        // User, role and driver record are saved together or not at all
        // (returning early without CommitAsync rolls everything back).
        await using var tx = await _db.Database.BeginTransactionAsync();

        var password = string.IsNullOrWhiteSpace(model.Password)
            ? PasswordGenerator.Generate()
            : model.Password;

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName.Trim(),
            PhoneNumber = model.PhoneNumber?.Trim(),
            EmailConfirmed = true,
            IsActive = true,
            MustChangePassword = true,
            AccountType = accountType
        };

        var created = await _users.CreateAsync(user, password);
        if (!created.Succeeded)
            return Fail(created.Errors.Select(e => e.Description).ToArray());

        var inRole = await _users.AddToRoleAsync(user, model.SelectedRole);
        if (!inRole.Succeeded)
            return Fail(inRole.Errors.Select(e => e.Description).ToArray());

        if (isDriver)
        {
            _db.Drivers.Add(new Driver
            {
                ApplicationUserId = user.Id,
                FullName = model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber!.Trim(),
                Email = model.Email,
                LicenseNumber = license!,
                LicenseExpiryDate = model.LicenseExpiryDate!.Value,
                EmploymentStatus = EmploymentStatus.Active,
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }
        else if (isCustomer)
        {
            _db.Customers.Add(new Customer
            {
                ApplicationUserId = user.Id,
                FullName = model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber!.Trim(),
                Email = model.Email,
                Address = model.Address!.Trim(),
                CreatedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
        }

        await tx.CommitAsync();
        return new EmployeeCreationResult(true, user.Id, password, new List<string>());
    }

    private static EmployeeCreationResult Fail(params string[] errors)
        => new(false, null, null, errors.ToList());
}