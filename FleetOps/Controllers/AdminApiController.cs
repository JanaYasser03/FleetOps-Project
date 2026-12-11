using FleetOps.Data;
using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using FleetOps.Services.Accounts;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/admin/employees")]
[Authorize(Roles = "Admin")]
public class AdminApiController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly IEmployeeService _employees;
    private readonly ApplicationDbContext _db;

    public AdminApiController(
        UserManager<ApplicationUser> users,
        IEmployeeService employees,
        ApplicationDbContext db)
    {
        _users = users;
        _employees = employees;
        _db = db;
    }

    /// <summary>Lists all accounts with their roles.</summary>
    [HttpGet]
    public async Task<ActionResult<List<AdminUserDto>>> GetAll()
    {
        var users = await _users.Users.AsNoTracking().OrderBy(u => u.FullName).ToListAsync();

        var roleLookup = (await (
                from ur in _db.UserRoles
                join r in _db.Roles on ur.RoleId equals r.Id
                select new { ur.UserId, RoleName = r.Name! })
            .ToListAsync())
            .ToLookup(x => x.UserId, x => x.RoleName);

        return users.Select(u => new AdminUserDto
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email ?? string.Empty,
            PhoneNumber = u.PhoneNumber,
            IsActive = u.IsActive,
            MustChangePassword = u.MustChangePassword,
            Roles = roleLookup[u.Id].ToList()
        }).ToList();
    }

    /// <summary>Creates an employee with a generated temporary password. For role Driver, phone and licence fields are required and a Driver record is created too.</summary>
    [HttpPost]
    public async Task<ActionResult<EmployeeCreatedDto>> Create(CreateEmployeeViewModel input)
    {
        var result = await _employees.CreateAsync(input);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);
            return ValidationProblem(ModelState);
        }

        return StatusCode(StatusCodes.Status201Created, new EmployeeCreatedDto
        {
            UserId = result.UserId!,
            Email = input.Email,
            Role = input.SelectedRole,
            TemporaryPassword = result.GeneratedPassword!
        });
    }

    /// <summary>Updates name and phone. (Email, role and status are not changed here.)</summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<AdminUserDto>> Update(string id, AdminUpdateUserDto input)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is null) return NotFound(new { message = "User not found." });

        var fullName = input.FullName.Trim();
        var phone = string.IsNullOrWhiteSpace(input.PhoneNumber) ? null : input.PhoneNumber.Trim();

        user.FullName = fullName;
        user.PhoneNumber = phone;

        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError(string.Empty, e.Description);
            return ValidationProblem(ModelState);
        }

        // Keep the driver's own copy in sync.
        var driver = await _db.Drivers.FirstOrDefaultAsync(d => d.ApplicationUserId == user.Id);
        if (driver is not null)
        {
            driver.FullName = fullName;
            if (phone is not null) driver.PhoneNumber = phone;
            await _db.SaveChangesAsync();
        }

        return await ToDtoAsync(user);
    }

    /// <summary>Activates or deactivates an account. An admin cannot deactivate their own account.</summary>
    [HttpPatch("{id}/status")]
    public async Task<ActionResult<AdminUserDto>> SetStatus(string id, SetStatusDto input)
    {
        var user = await _users.FindByIdAsync(id);
        if (user is null) return NotFound(new { message = "User not found." });

        if (user.Id == _users.GetUserId(User) && !input.IsActive)
            return BadRequest(new { message = "You cannot deactivate your own account." });

        user.IsActive = input.IsActive;

        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
            return BadRequest(new { message = "Could not update the account status." });

        if (!input.IsActive)
            await _users.UpdateSecurityStampAsync(user);   // invalidates existing sign-ins

        return await ToDtoAsync(user);
    }

    private async Task<AdminUserDto> ToDtoAsync(ApplicationUser u) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email ?? string.Empty,
        PhoneNumber = u.PhoneNumber,
        IsActive = u.IsActive,
        MustChangePassword = u.MustChangePassword,
        Roles = await _users.GetRolesAsync(u)
    };
}