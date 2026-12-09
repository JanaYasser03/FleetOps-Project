using FleetOps.Contracts.Assignments;
using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Services.Deliveries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers.Api;

/// <summary>
/// Delivery assignments over HTTP. Creating one goes through DeliveryService, so the API
/// applies exactly the same availability rules as the Assign page: vehicle status and
/// capacity, expired documents, overlapping deliveries, driver shift and licence.
/// </summary>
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

    // GET /api/assignments?status=Assigned&deliveryId=5&driverId=2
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

    // GET /api/assignments/5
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

    // POST /api/assignments
    [HttpPost]
    public async Task<ActionResult<AssignmentDto>> Create(CreateAssignmentDto input)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var userId = _userManager.GetUserId(User)!;

        // The service checks the delivery status and the availability of both resources.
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

        return CreatedAtAction(nameof(Get), new { id = created.AssignmentId }, ToDto(created));
    }

    // DELETE /api/assignments/5
    // Cancels the assignment and puts the delivery back to Pending, exactly like the
    // Unassign button, so the delivery can be assigned again.
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var assignment = await _context.DeliveryAssignments
            .FirstOrDefaultAsync(a => a.AssignmentId == id);

        if (assignment == null) return NotFound();

        if (assignment.Status != AssignmentStatus.Assigned &&
            assignment.Status != AssignmentStatus.InProgress)
        {
            return Conflict(new { message = $"This assignment is already {assignment.Status} and cannot be cancelled." });
        }

        var userId = _userManager.GetUserId(User)!;

        var error = await _deliveries.ChangeStatusAsync(
            assignment.DeliveryId, DeliveryStatus.Pending, userId, "Assignment cancelled from the API");

        if (error != null)
        {
            return Conflict(new { message = error });
        }

        return NoContent();
    }

    // ----- mapping (entities never leave the API) -----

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
        Status = assignment.Status
    };
}
