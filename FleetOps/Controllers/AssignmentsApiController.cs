using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using FleetOps.Services.Deliveries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/assignments")]
[Authorize(Roles = "Admin,FleetManager,Dispatcher")]
public class AssignmentsApiController : ControllerBase
{
    private readonly IAssignmentService _assignments;
    private readonly IDeliveryService _deliveries;
    private readonly UserManager<ApplicationUser> _userManager;

    public AssignmentsApiController(
        IAssignmentService assignments,
        IDeliveryService deliveries,
        UserManager<ApplicationUser> userManager)
    {
        _assignments = assignments;
        _deliveries = deliveries;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<ActionResult<List<AssignmentDto>>> GetAll(
        AssignmentStatus? status, int? deliveryId, int? driverId)
    {
        var assignments = await _assignments.GetFilteredAsync(status, deliveryId, driverId);
        return assignments.Select(ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AssignmentDto>> Get(int id)
    {
        var assignment = await _assignments.GetByIdAsync(id);
        if (assignment == null) return NotFound();

        return ToDto(assignment);
    }

    /// <summary>The vehicles and drivers that can take this delivery, for the assignment dialog.</summary>
    [HttpGet("options/{deliveryId:int}")]
    public async Task<ActionResult<AssignmentOptionsDto>> GetOptions(int deliveryId)
    {
        if (await _deliveries.GetByIdAsync(deliveryId) is null) return NotFound();

        var vehicles = await _deliveries.GetAvailableVehiclesAsync(deliveryId);
        var drivers = await _deliveries.GetAvailableDriversAsync(deliveryId);

        return new AssignmentOptionsDto
        {
            Vehicles = vehicles.Select(v => new AssignmentVehicleOptionDto
            {
                VehicleId = v.VehicleId,
                PlateNumber = v.PlateNumber,
                Status = v.Status.ToString()
            }).ToList(),
            Drivers = drivers.Select(d => new AssignmentDriverOptionDto
            {
                DriverId = d.DriverId,
                FullName = d.FullName
            }).ToList()
        };
    }

    [HttpPost]
    public async Task<ActionResult<AssignmentDto>> Create(CreateAssignmentDto input)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var userId = _userManager.GetUserId(User)!;
        var (error, created) = await _assignments.CreateAsync(
            input.DeliveryId, input.VehicleId, input.DriverId, input.Reason, userId);

        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);
            return ValidationProblem(ModelState);
        }

        return CreatedAtAction(nameof(Get), new { id = created!.AssignmentId }, ToDto(created));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateAssignmentDto input)
    {
        var userId = _userManager.GetUserId(User)!;
        var result = await _assignments.UpdateAsync(id, input.VehicleId, input.DriverId, input.Reason, userId);

        if (!result.Found) return NotFound();
        if (result.IsConflict) return Conflict(new { message = result.ConflictMessage });

        if (result.FieldErrors.Count > 0)
        {
            foreach (var err in result.FieldErrors)
                ModelState.AddModelError(err.Key, err.Value);
            return ValidationProblem(ModelState);
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, [FromQuery] string? reason = null)
    {
        var userId = _userManager.GetUserId(User)!;
        var (found, conflictError, badRequestError) = await _assignments.CancelAsync(id, reason, userId);

        if (!found) return NotFound();
        if (conflictError != null) return Conflict(new { message = conflictError });
        if (badRequestError != null) return BadRequest(new { message = badRequestError });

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
