using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

/// <summary>
/// The driver's own dashboard: the deliveries assigned to the signed-in driver.
/// Member 5 owns the full driver dashboard; this page keeps the post-login redirect
/// working and already shows real data.
/// </summary>
[Authorize(Roles = FleetRoles.Driver)]
public class DriverDashboardController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DriverDashboardController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // GET /DriverDashboard
    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;

        var driver = await _context.Drivers
            .FirstOrDefaultAsync(d => d.UserId == userId);

        var assignments = new List<DeliveryAssignment>();

        if (driver != null)
        {
            assignments = await _context.DeliveryAssignments
                .Include(a => a.Delivery).ThenInclude(d => d!.Customer)
                .Include(a => a.Vehicle)
                .Where(a => a.DriverId == driver.DriverId)
                .OrderByDescending(a => a.AssignedAt)
                .ToListAsync();
        }

        ViewData["DriverName"] = driver?.FullName ?? User.Identity?.Name;
        ViewData["LicenceExpiry"] = driver?.LicenseExpiryDate;

        return View(assignments);
    }
}
