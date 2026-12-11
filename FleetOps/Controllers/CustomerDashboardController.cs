using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.Customer)]
public class CustomerDashboardController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public CustomerDashboardController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);

        var deliveries = new List<Delivery>();

        if (customer != null)
        {
            deliveries = await _context.Deliveries
                .Where(d => d.CustomerId == customer.CustomerId)
                .OrderByDescending(d => d.ScheduledDate)
                .ToListAsync();
        }

        ViewData["CustomerName"] = customer?.FullName ?? User.Identity?.Name;
        ViewData["CustomerAddress"] = customer?.Address;

        return View(deliveries);
    }
}
