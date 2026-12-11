using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Route = FleetOps.Models.Route;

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

    public async Task<IActionResult> Details(int id)
    {
        var route = await _context.Routes
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.RouteId == id);

        if (route == null)
            return NotFound();

        return View(route);
    }

    public async Task<IActionResult> Create(int deliveryId)
    {
        var delivery = await _context.Deliveries
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
            return NotFound();

        var existing = await _context.Routes
            .FirstOrDefaultAsync(r => r.DeliveryId == deliveryId);

        if (existing != null)
            return RedirectToAction(nameof(Details), new { id = existing.RouteId });

        ViewData["EstimatedMinutes"] = 60;

        return View(new Route
        {
            DeliveryId = delivery.DeliveryId,
            StartLocation = delivery.PickupAddress,
            EndLocation = delivery.DeliveryAddress
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Route route, int estimatedMinutes)
    {
        if (!await _context.Deliveries.AnyAsync(d => d.DeliveryId == route.DeliveryId))
        {
            ModelState.AddModelError(nameof(Route.DeliveryId), "There is no delivery with this id.");
        }
        else if (await _context.Routes.AnyAsync(r => r.DeliveryId == route.DeliveryId))
        {
            ModelState.AddModelError(nameof(Route.DeliveryId), "This delivery already has a route.");
        }

        if (estimatedMinutes < 0 || estimatedMinutes > 1439)
            ModelState.AddModelError("estimatedMinutes", "Estimated minutes must be between 0 and 1439 (23 hours 59 minutes), because a route cannot last 24 hours or more.");

        if (!ModelState.IsValid)
        {
            ViewData["EstimatedMinutes"] = estimatedMinutes;
            return View(route);
        }

        route.StartLocation = route.StartLocation.Trim();
        route.EndLocation = route.EndLocation.Trim();
        route.EstimatedDuration = TimeSpan.FromMinutes(estimatedMinutes);
        route.RouteStatus = RouteStatus.Planned;
        route.CreatedAt = DateTime.UtcNow;

        _context.Routes.Add(route);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Route created.";

        return RedirectToAction(nameof(Details), new { id = route.RouteId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddStop(int routeId, string location, StopType stopType, DateTime? estimatedArrival)
    {
        var route = await _context.Routes
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.RouteId == routeId);

        if (route == null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Choose a stop type from the list.";
            return RedirectToAction(nameof(Details), new { id = routeId });
        }

        if (string.IsNullOrWhiteSpace(location))
        {
            TempData["Error"] = "Enter a stop location.";
            return RedirectToAction(nameof(Details), new { id = routeId });
        }

        location = location.Trim();

        if (location.Length > 300)
        {
            TempData["Error"] = "Stop location cannot be longer than 300 characters.";
            return RedirectToAction(nameof(Details), new { id = routeId });
        }

        _context.RouteStops.Add(new RouteStop
        {
            RouteId = route.RouteId,
            StopOrder = route.Stops.Count == 0 ? 1 : route.Stops.Max(s => s.StopOrder) + 1,
            Location = location,
            StopType = stopType,
            EstimatedArrival = estimatedArrival
        });

        await _context.SaveChangesAsync();

        TempData["Success"] = "Stop added.";

        return RedirectToAction(nameof(Details), new { id = routeId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteStop(int id)
    {
        var stop = await _context.RouteStops
            .FirstOrDefaultAsync(s => s.RouteStopId == id);

        if (stop == null)
            return NotFound();

        var routeId = stop.RouteId;

        _context.RouteStops.Remove(stop);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Stop removed.";

        return RedirectToAction(nameof(Details), new { id = routeId });
    }
}
