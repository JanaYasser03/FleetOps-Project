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

        Driver? driverProfile = null;
        Customer? customerProfile = null;

        // Only retrieve a Driver profile for actual Drivers.
        if (await _userManager.IsInRoleAsync(user, "Driver"))
        {
            driverProfile = await _db.Drivers
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.ApplicationUserId == user.Id);
        }

        // Only retrieve a Customer profile for actual Customers.
        if (await _userManager.IsInRoleAsync(user, "Customer"))
        {
            customerProfile = await _db.Customers
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.ApplicationUserId == user.Id);
        }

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
