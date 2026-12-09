using FleetOps.Contracts.Routes;
using FleetOps.Data;
using FleetOps.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

// The entity is called Route, which clashes with Microsoft.AspNetCore.Routing.Route.
using Route = FleetOps.Models.Route;

namespace FleetOps.Controllers.Api;

/// <summary>
/// Routes and their stops over HTTP. One route per delivery, the same rule as the web page.
/// </summary>
[ApiController]
[Route("api/routes")]
[Authorize(Roles = "Admin,FleetManager,Dispatcher")]
public class RoutesApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public RoutesApiController(ApplicationDbContext context) => _context = context;

    // GET /api/routes?deliveryId=5&status=Planned
    [HttpGet]
    public async Task<ActionResult<List<RouteDto>>> GetAll(int? deliveryId, RouteStatus? status)
    {
        var query = _context.Routes
            .Include(r => r.Stops)
            .AsQueryable();

        if (deliveryId.HasValue)
        {
            query = query.Where(r => r.DeliveryId == deliveryId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.RouteStatus == status.Value);
        }

        var routes = await query
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return routes.Select(ToDto).ToList();
    }

    // GET /api/routes/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RouteDto>> Get(int id)
    {
        var route = await _context.Routes
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.RouteId == id);

        if (route == null) return NotFound();

        return ToDto(route);
    }

    // POST /api/routes
    [HttpPost]
    public async Task<ActionResult<RouteDto>> Create(CreateRouteDto input)
    {
        if (!await _context.Deliveries.AnyAsync(d => d.DeliveryId == input.DeliveryId))
        {
            ModelState.AddModelError(nameof(input.DeliveryId), "There is no delivery with this id.");
        }
        else if (await _context.Routes.AnyAsync(r => r.DeliveryId == input.DeliveryId))
        {
            ModelState.AddModelError(nameof(input.DeliveryId), "This delivery already has a route.");
        }

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var route = new Route
        {
            DeliveryId = input.DeliveryId,
            StartLocation = input.StartLocation.Trim(),
            EndLocation = input.EndLocation.Trim(),
            EstimatedDistance = input.EstimatedDistance,
            EstimatedDuration = TimeSpan.FromMinutes(input.EstimatedMinutes),
            RouteStatus = RouteStatus.Planned,
            CreatedAt = DateTime.UtcNow
        };

        _context.Routes.Add(route);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = route.RouteId }, ToDto(route));
    }

    // PUT /api/routes/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateRouteDto input)
    {
        var route = await _context.Routes.FirstOrDefaultAsync(r => r.RouteId == id);
        if (route == null) return NotFound();

        route.StartLocation = input.StartLocation.Trim();
        route.EndLocation = input.EndLocation.Trim();
        route.EstimatedDistance = input.EstimatedDistance;
        route.EstimatedDuration = TimeSpan.FromMinutes(input.EstimatedMinutes);
        route.RouteStatus = input.RouteStatus;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    // DELETE /api/routes/5  (its stops are deleted with it)
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var route = await _context.Routes.FirstOrDefaultAsync(r => r.RouteId == id);
        if (route == null) return NotFound();

        _context.Routes.Remove(route);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // POST /api/routes/5/stops
    [HttpPost("{id:int}/stops")]
    public async Task<ActionResult<RouteStopDto>> AddStop(int id, AddRouteStopDto input)
    {
        var route = await _context.Routes
            .Include(r => r.Stops)
            .FirstOrDefaultAsync(r => r.RouteId == id);

        if (route == null) return NotFound();

        // Stops are visited in this order, so a new stop goes last.
        var nextOrder = route.Stops.Count == 0 ? 1 : route.Stops.Max(s => s.StopOrder) + 1;

        var stop = new RouteStop
        {
            RouteId = route.RouteId,
            StopOrder = nextOrder,
            Location = input.Location.Trim(),
            StopType = input.StopType,
            EstimatedArrival = input.EstimatedArrival
        };

        _context.RouteStops.Add(stop);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = route.RouteId }, ToDto(stop));
    }

    // DELETE /api/routes/5/stops/7
    [HttpDelete("{id:int}/stops/{stopId:int}")]
    public async Task<IActionResult> DeleteStop(int id, int stopId)
    {
        var stop = await _context.RouteStops
            .FirstOrDefaultAsync(s => s.RouteStopId == stopId && s.RouteId == id);

        if (stop == null) return NotFound();

        _context.RouteStops.Remove(stop);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // ----- mapping (entities never leave the API) -----

    private static RouteDto ToDto(Route route) => new()
    {
        RouteId = route.RouteId,
        DeliveryId = route.DeliveryId,
        StartLocation = route.StartLocation,
        EndLocation = route.EndLocation,
        EstimatedDistance = route.EstimatedDistance,
        EstimatedMinutes = (int)route.EstimatedDuration.TotalMinutes,
        RouteStatus = route.RouteStatus,
        CreatedAt = route.CreatedAt,
        StopCount = route.Stops.Count,
        Stops = route.Stops
            .OrderBy(s => s.StopOrder)
            .Select(ToDto)
            .ToList()
    };

    private static RouteStopDto ToDto(RouteStop stop) => new()
    {
        RouteStopId = stop.RouteStopId,
        StopOrder = stop.StopOrder,
        Location = stop.Location,
        StopType = stop.StopType,
        EstimatedArrival = stop.EstimatedArrival
    };
}
