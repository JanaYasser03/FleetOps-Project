using FleetOps.Data;
using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using FleetOps.Services.Deliveries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/assignments")]
[Authorize(Roles = "Admin,FleetManager,Dispatcher")]
public class AssignmentsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IDeliveryService _deliveries;
    private readonly UserManager<ApplicationUser> _userManager;

    public AssignmentsApiController(
        ApplicationDbContext context,
        IDeliveryService deliveries,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _deliveries = deliveries;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<ActionResult<List<AssignmentDto>>> GetAll(
        AssignmentStatus? status, int? deliveryId, int? driverId)
    {
        var query = _context.DeliveryAssignments
            .Include(a => a.Delivery)
            .Include(a => a.Vehicle)
            .Include(a => a.Driver)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(a => a.Status == status.Value);
        }

        if (deliveryId.HasValue)
        {
            query = query.Where(a => a.DeliveryId == deliveryId.Value);
        }

        if (driverId.HasValue)
        {
            query = query.Where(a => a.DriverId == driverId.Value);
        }

        var assignments = await query
            .OrderByDescending(a => a.AssignedAt)
            .ToListAsync();

        return assignments.Select(ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AssignmentDto>> Get(int id)
    {
        var assignment = await _context.DeliveryAssignments
            .Include(a => a.Delivery)
            .Include(a => a.Vehicle)
            .Include(a => a.Driver)
            .FirstOrDefaultAsync(a => a.AssignmentId == id);

        if (assignment == null) return NotFound();

        return ToDto(assignment);
    }

    [HttpPost]
    public async Task<ActionResult<AssignmentDto>> Create(CreateAssignmentDto input)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var userId = _userManager.GetUserId(User)!;

        var error = await _deliveries.AssignAsync(input.DeliveryId, input.VehicleId, input.DriverId, userId);

        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);
            return ValidationProblem(ModelState);
        }

        var created = await _context.DeliveryAssignments
            .Include(a => a.Delivery)
            .Include(a => a.Vehicle)
            .Include(a => a.Driver)
            .Where(a => a.DeliveryId == input.DeliveryId)
            .OrderByDescending(a => a.AssignmentId)
            .FirstAsync();

        created.Reason = string.IsNullOrWhiteSpace(input.Reason) ? null : input.Reason.Trim();

        var delivery = await _context.Deliveries.FirstAsync(d => d.DeliveryId == created.DeliveryId);
        DeliveryTimeline.Note(_context, delivery, _userManager.GetUserId(User)!,
            $"Assigned {created.Vehicle?.PlateNumber ?? "vehicle"} to {created.Driver?.FullName ?? "driver"}" +
            (string.IsNullOrWhiteSpace(input.Reason) ? "." : $": {input.Reason.Trim()}"));
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = created.AssignmentId }, ToDto(created));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateAssignmentDto input)
    {
        var assignment = await _context.DeliveryAssignments
            .Include(a => a.Vehicle)
            .Include(a => a.Driver)
            .FirstOrDefaultAsync(a => a.AssignmentId == id);

        if (assignment == null) return NotFound();

        if (assignment.Status != AssignmentStatus.Assigned)
        {
            return Conflict(new { message = $"Only an Assigned assignment can be changed (this one is {assignment.Status})." });
        }

        if (input.VehicleId != assignment.VehicleId)
        {
            var vehicles = await _deliveries.GetAvailableVehiclesAsync(assignment.DeliveryId);

            if (!vehicles.Any(v => v.VehicleId == input.VehicleId))
            {
                ModelState.AddModelError(
                    nameof(input.VehicleId),
                    "This vehicle is not available for the delivery (status, capacity or another delivery at the same time).");
            }
        }

        if (input.DriverId != assignment.DriverId)
        {
            var drivers = await _deliveries.GetAvailableDriversAsync(assignment.DeliveryId);

            if (!drivers.Any(d => d.DriverId == input.DriverId))
            {
                ModelState.AddModelError(
                    nameof(input.DriverId),
                    "This driver is not available for the delivery (shift, licence or another delivery at the same time).");
            }
        }

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var previous = $"{assignment.Vehicle?.PlateNumber ?? "?"} / {assignment.Driver?.FullName ?? "?"}";

        assignment.VehicleId = input.VehicleId;
        assignment.DriverId = input.DriverId;
        assignment.Reason = string.IsNullOrWhiteSpace(input.Reason) ? null : input.Reason.Trim();

        var nextVehicle = await _context.Vehicles.Where(v => v.VehicleId == input.VehicleId)
            .Select(v => v.PlateNumber).FirstOrDefaultAsync() ?? $"vehicle {input.VehicleId}";
        var nextDriver = await _context.Drivers.Where(d => d.DriverId == input.DriverId)
            .Select(d => d.FullName).FirstOrDefaultAsync() ?? $"driver {input.DriverId}";

        var delivery = await _context.Deliveries.FirstAsync(d => d.DeliveryId == assignment.DeliveryId);
        DeliveryTimeline.Note(_context, delivery, _userManager.GetUserId(User)!,
            $"Assignment changed from {previous} to {nextVehicle} / {nextDriver}" +
            (assignment.Reason is null ? "." : $": {assignment.Reason}"));

        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, [FromQuery] string? reason = null)
    {
        var assignment = await _context.DeliveryAssignments
            .FirstOrDefaultAsync(a => a.AssignmentId == id);

        if (assignment == null) return NotFound();

        if (assignment.Status == AssignmentStatus.InProgress)
        {
            return Conflict(new { message = "This assignment is already in progress, so it cannot be cancelled. Mark the delivery delivered or failed instead." });
        }

        if (assignment.Status != AssignmentStatus.Assigned)
        {
            return Conflict(new { message = $"This assignment is already {assignment.Status} and cannot be cancelled." });
        }

        var userId = _userManager.GetUserId(User)!;

        if (string.IsNullOrWhiteSpace(reason))
            return BadRequest(new { message = "Please give the reason for cancelling the assignment." });

        assignment.Reason = reason.Trim();

        var error = await _deliveries.ChangeStatusAsync(
            assignment.DeliveryId, DeliveryStatus.Pending, userId, $"Assignment cancelled: {assignment.Reason}");

        if (error != null)
        {
            return Conflict(new { message = error });
        }

        return NoContent();
    }


    private static AssignmentDto ToDto(DeliveryAssignment assignment) => new()
    {
        AssignmentId = assignment.AssignmentId,
        DeliveryId = assignment.DeliveryId,
        DeliveryScheduledDate = assignment.Delivery?.ScheduledDate,
        VehicleId = assignment.VehicleId,
        VehiclePlateNumber = assignment.Vehicle?.PlateNumber,
        DriverId = assignment.DriverId,
        DriverName = assignment.Driver?.FullName,
        AssignedByUserId = assignment.AssignedByUserId,
        AssignedAt = assignment.AssignedAt,
        StartedAt = assignment.StartedAt,
        CompletedAt = assignment.CompletedAt,
        Status = assignment.Status,
        Reason = assignment.Reason
    };
}
