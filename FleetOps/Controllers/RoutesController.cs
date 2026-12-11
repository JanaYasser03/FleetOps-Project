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

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var route = await _context.Routes
            .FirstOrDefaultAsync(r => r.RouteId == id);

        if (route == null)
            return NotFound();

        ViewData["EstimatedMinutes"] = (int)route.EstimatedDuration.TotalMinutes;

        return View(route);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Route route, int estimatedMinutes)
    {
        var existing = await _context.Routes
            .FirstOrDefaultAsync(r => r.RouteId == id);

        if (existing == null)
            return NotFound();

        var delivery = await _context.Deliveries
            .FirstOrDefaultAsync(d => d.DeliveryId == existing.DeliveryId);

        if (delivery == null)
            return NotFound();

        if (delivery.Status == DeliveryStatus.Delivered || delivery.Status == DeliveryStatus.Cancelled)
        {
            ModelState.AddModelError(string.Empty,
                $"This delivery is already {delivery.Status}, so its route can no longer be edited.");
        }

        if (estimatedMinutes < 0 || estimatedMinutes > 1439)
            ModelState.AddModelError("estimatedMinutes", "Estimated minutes must be between 0 and 1439 (23 hours 59 minutes), because a route cannot last 24 hours or more.");

        if (route.RouteStatus == RouteStatus.InProgress && delivery.Status != DeliveryStatus.InTransit)
            ModelState.AddModelError(nameof(Route.RouteStatus), "A route can only be in progress while its delivery is in transit.");

        if (route.RouteStatus == RouteStatus.Completed && delivery.Status != DeliveryStatus.Delivered)
            ModelState.AddModelError(nameof(Route.RouteStatus), "A route can only be completed once its delivery is delivered.");

        if (route.RouteStatus == RouteStatus.Cancelled && delivery.Status != DeliveryStatus.Cancelled)
            ModelState.AddModelError(nameof(Route.RouteStatus), "A route can only be cancelled once its delivery is cancelled.");

        if (!ModelState.IsValid)
        {
            route.RouteId = id;
            route.DeliveryId = existing.DeliveryId;
            route.CreatedAt = existing.CreatedAt;

            ViewData["EstimatedMinutes"] = estimatedMinutes;

            return View(route);
        }

        existing.StartLocation = route.StartLocation.Trim();
        existing.EndLocation = route.EndLocation.Trim();
        existing.EstimatedDistance = route.EstimatedDistance;
        existing.EstimatedDuration = TimeSpan.FromMinutes(estimatedMinutes);
        existing.RouteStatus = route.RouteStatus;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Route updated.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var route = await _context.Routes
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.RouteId == id);

        if (route == null)
            return NotFound();

        var delivery = await _context.Deliveries
            .FirstOrDefaultAsync(d => d.DeliveryId == route.DeliveryId);

        if (route.RouteStatus == RouteStatus.InProgress
            || (delivery != null && (delivery.Status == DeliveryStatus.InTransit
                                  || delivery.Status == DeliveryStatus.Delivered)))
        {
            TempData["Error"] =
                "This route is already being driven or its delivery is done, so it cannot be deleted.";

            return RedirectToAction(nameof(Details), new { id });
        }

        _context.RouteStops.RemoveRange(route.Stops);
        _context.Routes.Remove(route);

        await _context.SaveChangesAsync();

        TempData["Success"] = "Route deleted.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditStop(int id, string location, StopType stopType, DateTime? estimatedArrival)
    {
        var stop = await _context.RouteStops
            .FirstOrDefaultAsync(s => s.RouteStopId == id);

        if (stop == null)
            return NotFound();

        var routeId = stop.RouteId;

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

        stop.Location = location;
        stop.StopType = stopType;
        stop.EstimatedArrival = estimatedArrival;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Stop updated.";

        return RedirectToAction(nameof(Details), new { id = routeId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveStop(int id, string direction)
    {
        var stop = await _context.RouteStops
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.RouteStopId == id);

        if (stop == null)
            return NotFound();

        var routeId = stop.RouteId;

        var ids = await _context.RouteStops
            .AsNoTracking()
            .Where(s => s.RouteId == routeId)
            .OrderBy(s => s.StopOrder)
            .Select(s => s.RouteStopId)
            .ToListAsync();

        var index = ids.IndexOf(id);
        var target = string.Equals(direction, "up", StringComparison.OrdinalIgnoreCase) ? index - 1 : index + 1;

        if (index < 0 || target < 0 || target >= ids.Count)
        {
            TempData["Error"] = "That stop is already at the end of the list.";

            return RedirectToAction(nameof(Details), new { id = routeId });
        }

        (ids[index], ids[target]) = (ids[target], ids[index]);

        // Two passes so a unique (route, order) index is never violated mid-update.
        await _context.RouteStops
            .Where(s => s.RouteId == routeId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.StopOrder, s => s.StopOrder + 1000));

        for (var i = 0; i < ids.Count; i++)
        {
            var stopId = ids[i];
            var order = i + 1;

            await _context.RouteStops
                .Where(s => s.RouteStopId == stopId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.StopOrder, order));
        }

        TempData["Success"] = "Stop order updated.";

        return RedirectToAction(nameof(Details), new { id = routeId });
    }
}
