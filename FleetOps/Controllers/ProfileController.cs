using FleetOps.Data;
using FleetOps.Models;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

[Authorize]
public class ProfileController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;

    public ProfileController(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext db)
    {
        _userManager = userManager;
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return NotFound();

        var roles = await _userManager.GetRolesAsync(user);

        var driverProfile = await _db.Drivers
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.ApplicationUserId == user.Id);

        var customerProfile = await _db.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.ApplicationUserId == user.Id);

        var model = new ProfileViewModel
        {
            User = user,
            Roles = roles,
            DriverProfile = driverProfile,
            CustomerProfile = customerProfile
        };

        return View(model);
    }
}
