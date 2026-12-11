using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/drivers")]
[Authorize(Roles = "Admin,FleetManager")]
public class DriversApiController : ControllerBase
{
    private readonly IDriverService _drivers;
    private readonly UserManager<ApplicationUser> _users;

    public DriversApiController(IDriverService drivers, UserManager<ApplicationUser> users)
    {
        _drivers = drivers;
        _users = users;
    }

    [HttpGet]
    public async Task<ActionResult<List<Driver>>> GetAll(string? search, EmploymentStatus? status)
        => await _drivers.GetAllAsync(search, status);

    [HttpGet("unlinked-users")]
    public async Task<IActionResult> GetUnlinkedUsers(string? includeUserId)
    {
        var users = await _drivers.GetUnlinkedUserAccountsAsync(includeUserId);
        return Ok(users.Select(u => new { u.Id, u.FullName, u.Email }));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Driver>> Get(int id)
    {
        var driver = await _drivers.GetByIdAsync(id);
        if (driver is null) return NotFound();
        return driver;
    }

    [HttpPost]
    public async Task<ActionResult<Driver>> Create(DriverCreateRequest input)
    {
        if (await _drivers.LicenseNumberExistsAsync(input.LicenseNumber.Trim(), excludeDriverId: null))
            ModelState.AddModelError(nameof(Driver.LicenseNumber), "Another driver already has this licence number.");

        var hasPassword = !string.IsNullOrWhiteSpace(input.Password);
        var hasUserId = !string.IsNullOrWhiteSpace(input.ApplicationUserId);

        if (!hasPassword && !hasUserId)
            ModelState.AddModelError(nameof(Driver.ApplicationUserId), "Provide a Password (with Email) or choose an existing user account.");

        if (hasPassword && string.IsNullOrWhiteSpace(input.Email))
            ModelState.AddModelError(nameof(Driver.Email), "Email is required when setting a password.");

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        string userId;
        ApplicationUser? createdUser = null;

        if (hasPassword)
        {
            var email = input.Email!.Trim();
            createdUser = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = input.FullName.Trim(),
                PhoneNumber = input.PhoneNumber.Trim(),
                EmailConfirmed = true,
                IsActive = true,
                MustChangePassword = true,
                AccountType = AccountType.Driver
            };

            var res = await _users.CreateAsync(createdUser, input.Password!);
            if (!res.Succeeded)
            {
                foreach (var e in res.Errors)
                    ModelState.AddModelError(string.Empty, e.Description);
                return ValidationProblem(ModelState);
            }

            var roleRes = await _users.AddToRoleAsync(createdUser, FleetRoles.Driver);
            if (!roleRes.Succeeded)
            {
                await _users.DeleteAsync(createdUser);
                foreach (var e in roleRes.Errors)
                    ModelState.AddModelError(string.Empty, e.Description);
                return ValidationProblem(ModelState);
            }

            userId = createdUser.Id;
        }
        else
        {
            userId = input.ApplicationUserId!.Trim();
            if (await _drivers.UserAlreadyLinkedAsync(userId, excludeDriverId: null))
                ModelState.AddModelError(nameof(Driver.ApplicationUserId), "This user account is already linked to another driver.");
            else if (!(await _drivers.GetUnlinkedUserAccountsAsync(userId)).Any(u => u.Id == userId))
                ModelState.AddModelError(nameof(Driver.ApplicationUserId), "User account not found.");

            if (!ModelState.IsValid) return ValidationProblem(ModelState);
        }

        var driver = new Driver
        {
            ApplicationUserId = userId,
            FullName = input.FullName.Trim(),
            PhoneNumber = input.PhoneNumber.Trim(),
            Email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim(),
            LicenseNumber = input.LicenseNumber.Trim(),
            LicenseExpiryDate = input.LicenseExpiryDate,
            EmploymentStatus = input.EmploymentStatus
        };

        try
        {
            await _drivers.CreateAsync(driver);
            return CreatedAtAction(nameof(Get), new { id = driver.DriverId }, driver);
        }
        catch
        {
            if (createdUser is not null) await _users.DeleteAsync(createdUser);
            throw;
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Driver driver)
    {
        if (await _drivers.GetByIdAsync(id) is null) return NotFound();
        driver.DriverId = id;
        driver.ApplicationUser = null;
        driver.Shifts.Clear();

        await ValidateAsync(driver, excludeDriverId: id);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        await _drivers.UpdateAsync(driver);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (await _drivers.GetByIdAsync(id) is null) return NotFound();
        if (!await _drivers.DeleteAsync(id))
            return Conflict(new { message = "Driver is used by deliveries, fuel or expense records. Set EmploymentStatus to Terminated instead." });
        return NoContent();
    }

    private async Task ValidateAsync(Driver driver, int? excludeDriverId)
    {
        if (await _drivers.LicenseNumberExistsAsync(driver.LicenseNumber, excludeDriverId))
            ModelState.AddModelError(nameof(Driver.LicenseNumber), "Another driver already has this licence number.");

        if (!string.IsNullOrEmpty(driver.ApplicationUserId))
        {
            if (await _drivers.UserAlreadyLinkedAsync(driver.ApplicationUserId, excludeDriverId))
                ModelState.AddModelError(nameof(Driver.ApplicationUserId), "This user account is already linked to another driver.");
            else if (!(await _drivers.GetUnlinkedUserAccountsAsync(driver.ApplicationUserId)).Any(u => u.Id == driver.ApplicationUserId))
                ModelState.AddModelError(nameof(Driver.ApplicationUserId), "User account not found.");
        }
    }
}

public class DriverCreateRequest
{
    public string? ApplicationUserId { get; set; }

    [Required, StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }

    [Required, StringLength(80)]
    public string LicenseNumber { get; set; } = string.Empty;

    public DateOnly LicenseExpiryDate { get; set; }

    public EmploymentStatus EmploymentStatus { get; set; } = EmploymentStatus.Active;

    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    public string? Password { get; set; }
}
