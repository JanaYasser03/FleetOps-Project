using FleetOps.Data;
using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/profile")]
[Authorize]
public class ProfileApiController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly ApplicationDbContext _db;

    public ProfileApiController(UserManager<ApplicationUser> users, ApplicationDbContext db)
    {
        _users = users;
        _db = db;
    }

    /// <summary>Returns the profile of the logged-in user.</summary>
    [HttpGet]
    public async Task<ActionResult<ProfileDto>> Get()
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Unauthorized();

        return await ToDtoAsync(user);
    }

    /// <summary>Updates the full name and phone number of the logged-in user.</summary>
    [HttpPut]
    public async Task<ActionResult<ProfileDto>> Update(UpdateProfileDto input)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Unauthorized();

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

        // Keep the driver record in sync (drivers store their own copy of name and phone).
        var driver = await _db.Drivers.FirstOrDefaultAsync(d => d.ApplicationUserId == user.Id);
        if (driver is not null)
        {
            driver.FullName = fullName;
            if (phone is not null) driver.PhoneNumber = phone;
            await _db.SaveChangesAsync();
        }

        return await ToDtoAsync(user);
    }

    private async Task<ProfileDto> ToDtoAsync(ApplicationUser user) => new()
    {
        Id = user.Id,
        FullName = user.FullName,
        Email = user.Email,
        PhoneNumber = user.PhoneNumber,
        Roles = await _users.GetRolesAsync(user),
        IsActive = user.IsActive,
        CreatedAt = user.CreatedAt
    };
}