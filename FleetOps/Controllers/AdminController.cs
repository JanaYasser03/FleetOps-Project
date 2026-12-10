using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.Admin)]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly ApplicationDbContext _db;

    public AdminController(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _db = db;
    }

    [HttpGet]
    public IActionResult CreateEmployee()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEmployee(
        CreateEmployeeViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var allowedRoles = new[]
        {
            FleetRoles.FleetManager,
            FleetRoles.Dispatcher,
            FleetRoles.Driver,
            FleetRoles.Customer
        };

        if (!allowedRoles.Contains(model.SelectedRole))
        {
            ModelState.AddModelError(
                nameof(model.SelectedRole),
                "Invalid role selected.");

            return View(model);
        }

        if (!await _roleManager.RoleExistsAsync(model.SelectedRole))
        {
            ModelState.AddModelError(
                nameof(model.SelectedRole),
                "The selected role does not exist.");

            return View(model);
        }

        var isDriver = model.SelectedRole == FleetRoles.Driver;
        var normalizedLicense = model.LicenseNumber?.Trim();

        if (isDriver && !string.IsNullOrWhiteSpace(normalizedLicense))
        {
            var licenseExists = await _db.Drivers
                .AnyAsync(d => d.LicenseNumber == normalizedLicense);

            if (licenseExists)
            {
                ModelState.AddModelError(
                    nameof(model.LicenseNumber),
                    "A driver with this licence number already exists.");

                return View(model);
            }
        }

        var accountType = model.SelectedRole switch
        {
            FleetRoles.Driver => AccountType.Driver,
            FleetRoles.Customer => AccountType.Customer,
            _ => AccountType.Staff
        };

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            EmailConfirmed = true,
            IsActive = true,
            MustChangePassword = true,
            AccountType = accountType
        };

        await using var transaction = await _db.Database.BeginTransactionAsync();

        var result = await _userManager.CreateAsync(
            user, model.Password);

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync();

            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        var roleResult = await _userManager.AddToRoleAsync(
            user, model.SelectedRole);

        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync();
            await _userManager.DeleteAsync(user);

            foreach (var error in roleResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        if (isDriver)
        {
            var driver = new Driver
            {
                ApplicationUserId = user.Id,
                FullName = model.FullName.Trim(),
                PhoneNumber = model.PhoneNumber!.Trim(),
                Email = model.Email,
                LicenseNumber = normalizedLicense!,
                LicenseExpiryDate = model.LicenseExpiryDate!.Value,
                EmploymentStatus = EmploymentStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            _db.Drivers.Add(driver);
            await _db.SaveChangesAsync();
        }

        await transaction.CommitAsync();

        ViewBag.FullName = model.FullName;
        ViewBag.Email = model.Email;
        ViewBag.Role = model.SelectedRole;
        ViewBag.Password = model.Password;

        return View("EmployeeCreated");
    }

    [HttpGet]
    public async Task<IActionResult> Employees()
    {
        var employees = await _userManager.Users.ToListAsync();

        return View(employees);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(string id)
    {
        var employee = await _userManager.FindByIdAsync(id);

        if (employee == null)
            return NotFound();

        if (employee.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] =
                "You cannot deactivate your own account.";

            return RedirectToAction(nameof(Employees));
        }

        employee.IsActive = !employee.IsActive;

        var result = await _userManager.UpdateAsync(employee);

        TempData[result.Succeeded ? "Success" : "Error"] =
            result.Succeeded
                ? "Employee status updated successfully."
                : "Could not update employee status.";

        return RedirectToAction(nameof(Employees));
    }
}