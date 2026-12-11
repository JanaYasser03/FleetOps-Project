using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DeliveryRoute = FleetOps.Models.Route;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.StaffRoles)]
public class RoutesController : Controller
{
    private readonly ApplicationDbContext _context;

    public RoutesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var routes = await _context.Routes.ToListAsync();
        return View(routes);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int deliveryId)
    {
        var delivery = await _context.Deliveries
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
            return NotFound();

        var existingRoute = await _context.Routes
            .AnyAsync(r => r.DeliveryId == deliveryId);

        if (existingRoute)
        {
            TempData["Error"] = "A route already exists for this delivery.";
            return RedirectToAction("Details", "Deliveries",
                new { id = deliveryId });
        }

        var route = new DeliveryRoute
        {
            DeliveryId = delivery.DeliveryId,
            StartLocation = delivery.PickupAddress,
            EndLocation = delivery.DeliveryAddress,
            EstimatedDistance = 0,
            EstimatedDuration = TimeSpan.FromMinutes(60),
            CreatedAt = DateTime.UtcNow
        };

        ViewData["EstimatedMinutes"] = 60;

        return View(route);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
    DeliveryRoute model, int estimatedMinutes)
    {
        var delivery = await _context.Deliveries
            .FirstOrDefaultAsync(d => d.DeliveryId == model.DeliveryId);

        if (delivery == null)
            return NotFound();

        var existingRoute = await _context.Routes
            .AnyAsync(r => r.DeliveryId == model.DeliveryId);

        if (existingRoute)
        {
            ModelState.AddModelError("",
                "A route already exists for this delivery.");
        }

        if (estimatedMinutes < 0)
        {
            ModelState.AddModelError("estimatedMinutes",
                "Estimated duration cannot be negative.");
        }

        if (ModelState.IsValid)
        {
            model.EstimatedDuration =
                TimeSpan.FromMinutes(estimatedMinutes);

            model.CreatedAt = DateTime.UtcNow;

            _context.Routes.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Route created successfully.";

            return RedirectToAction("Details", "Deliveries",
                new { id = model.DeliveryId });
        }

        ViewData["EstimatedMinutes"] = estimatedMinutes;
        return View(model);
    }
}
