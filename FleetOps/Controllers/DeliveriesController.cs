using FleetOps.Data;
using FleetOps.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using FleetOps.Security;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.StaffRoles)]
public class DeliveriesController : Controller
{
    private readonly ApplicationDbContext _context;

    public DeliveriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search, DeliveryStatus? status)
    {
        var deliveries = _context.Deliveries
            .Include(d => d.Customer)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            deliveries = deliveries.Where(d =>
                (d.Customer != null && d.Customer.FullName.Contains(search)) ||
                d.PickupAddress.Contains(search) ||
                d.DeliveryAddress.Contains(search));
        }

        if (status.HasValue)
        {
            deliveries = deliveries.Where(d => d.Status == status.Value);
        }

        ViewData["Search"] = search;
        ViewData["Status"] = status;

        var result = await deliveries
            .OrderByDescending(d => d.ScheduledDate)
            .ToListAsync();

        return View(result);
    }
}