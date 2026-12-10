using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Deliveries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/deliveries")]
[Produces("application/json")]
[Authorize(Roles = FleetRoles.StaffRoles)]
public class DeliveriesApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly IDeliveryService _deliveries;

    public DeliveriesApiController(ApplicationDbContext db, IDeliveryService deliveries)
    {
        _db = db;
        _deliveries = deliveries;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    [HttpGet]
    [ProducesResponseType(typeof(List<DeliveryApiResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DeliveryApiResponse>>> GetAll(
        string? search, DeliveryStatus? status, int? customerId)
    {
        var query = _db.Deliveries.AsNoTracking().Include(d => d.Customer).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(d => d.PickupAddress.Contains(text)
                || d.DeliveryAddress.Contains(text)
                || (d.Customer != null && d.Customer.FullName.Contains(text)));
        }

        if (status.HasValue) query = query.Where(d => d.Status == status.Value);
        if (customerId.HasValue) query = query.Where(d => d.CustomerId == customerId.Value);

        var deliveries = await query.OrderByDescending(d => d.ScheduledDate).ToListAsync();
        return deliveries.Select(ToResponse).ToList();
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(DeliveryApiDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DeliveryApiDetails>> Get(int id)
    {
        var delivery = await _deliveries.GetByIdAsync(id);
        if (delivery is null) return NotFound();

        var assignment = delivery.Assignments
            .Where(a => a.Status != AssignmentStatus.Cancelled)
            .OrderByDescending(a => a.AssignedAt)
            .FirstOrDefault();

        return new DeliveryApiDetails
        {
            DeliveryId = delivery.DeliveryId,
            CustomerId = delivery.CustomerId,
            CustomerName = delivery.Customer?.FullName,
            PickupAddress = delivery.PickupAddress,
            DeliveryAddress = delivery.DeliveryAddress,
            ScheduledDate = delivery.ScheduledDate,
            DurationHours = delivery.DurationHours,
            RequiredCapacity = delivery.RequiredCapacity,
            Priority = delivery.Priority,
            Status = delivery.Status,
            CreatedAt = delivery.CreatedAt,
            DeliveredAt = delivery.DeliveredAt,
            Items = delivery.Items.Select(i => new DeliveryItemApiResponse
            {
                DeliveryItemId = i.DeliveryItemId,
                ItemName = i.ItemName,
                Quantity = i.Quantity,
                UnitWeight = i.UnitWeight
            }).ToList(),
            Assignment = assignment is null ? null : new DeliveryAssignmentApiResponse
            {
                AssignmentId = assignment.AssignmentId,
                VehicleId = assignment.VehicleId,
                VehiclePlate = assignment.Vehicle?.PlateNumber,
                DriverId = assignment.DriverId,
                DriverName = assignment.Driver?.FullName,
                Status = assignment.Status,
                AssignedAt = assignment.AssignedAt
            },
            History = delivery.StatusHistory
                .OrderBy(h => h.ChangedAt)
                .Select(h => new DeliveryHistoryApiResponse
                {
                    PreviousStatus = h.PreviousStatus,
                    NewStatus = h.NewStatus,
                    ChangedAt = h.ChangedAt,
                    Notes = h.Notes
                }).ToList()
        };
    }

    [HttpPost]
    [ProducesResponseType(typeof(DeliveryApiResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DeliveryApiResponse>> Create(DeliveryApiRequest input)
    {
        if (!await _db.Customers.AnyAsync(c => c.CustomerId == input.CustomerId))
            ModelState.AddModelError(nameof(DeliveryApiRequest.CustomerId), "Customer not found.");

        if (input.Items is null || input.Items.Count == 0)
            ModelState.AddModelError(nameof(DeliveryApiRequest.Items), "Add at least one item.");

        if (DateOnly.FromDateTime(input.ScheduledDate) < FleetRules.Today)
            ModelState.AddModelError(nameof(DeliveryApiRequest.ScheduledDate), "Choose today or a later date.");

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var delivery = new Delivery
        {
            CustomerId = input.CustomerId,
            PickupAddress = input.PickupAddress.Trim(),
            DeliveryAddress = input.DeliveryAddress.Trim(),
            ScheduledDate = input.ScheduledDate,
            DurationHours = input.DurationHours,
            RequiredCapacity = input.RequiredCapacity,
            Priority = input.Priority,
            Items = input.Items.Select(i => new DeliveryItem
            {
                ItemName = i.ItemName.Trim(),
                Quantity = i.Quantity,
                UnitWeight = i.UnitWeight
            }).ToList()
        };

        var id = await _deliveries.CreateAsync(delivery, CurrentUserId);

        var created = await _db.Deliveries.AsNoTracking()
            .Include(d => d.Customer)
            .FirstAsync(d => d.DeliveryId == id);

        return CreatedAtAction(nameof(Get), new { id }, ToResponse(created));
    }

    [HttpPost("{id:int}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ChangeStatus(int id, DeliveryStatusApiRequest input)
    {
        if (input.Status == DeliveryStatus.Assigned)
            return BadRequest(new { message = "Assign a vehicle and driver through the assignments API." });

        var error = await _deliveries.ChangeStatusAsync(id, input.Status, CurrentUserId, input.Notes);
        if (error == "Delivery not found.") return NotFound();
        if (error is not null) return BadRequest(new { message = error });

        return NoContent();
    }

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(int id, DeliveryCancelApiRequest input)
    {
        var error = await _deliveries.CancelAsync(id, CurrentUserId, input.Reason);
        if (error == "Delivery not found.") return NotFound();
        if (error is not null) return BadRequest(new { message = error });

        return NoContent();
    }

    private static DeliveryApiResponse ToResponse(Delivery delivery) => new()
    {
        DeliveryId = delivery.DeliveryId,
        CustomerId = delivery.CustomerId,
        CustomerName = delivery.Customer?.FullName,
        PickupAddress = delivery.PickupAddress,
        DeliveryAddress = delivery.DeliveryAddress,
        ScheduledDate = delivery.ScheduledDate,
        DurationHours = delivery.DurationHours,
        RequiredCapacity = delivery.RequiredCapacity,
        Priority = delivery.Priority,
        Status = delivery.Status,
        CreatedAt = delivery.CreatedAt,
        DeliveredAt = delivery.DeliveredAt
    };
}

public class DeliveryApiRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Please choose the customer.")]
    public int CustomerId { get; set; }

    [Required, StringLength(300)]
    public string PickupAddress { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string DeliveryAddress { get; set; } = string.Empty;

    public DateTime ScheduledDate { get; set; }

    [Range(typeof(decimal), "0.1", "1000")]
    public decimal DurationHours { get; set; } = DeliveryService.DefaultDurationHours;

    [Range(0.01, 99999999.99, ErrorMessage = "Required capacity must be greater than 0.")]
    public decimal RequiredCapacity { get; set; }

    public DeliveryPriority Priority { get; set; }

    public List<DeliveryItemApiRequest> Items { get; set; } = new();
}

public class DeliveryItemApiRequest
{
    [Required, StringLength(150)]
    public string ItemName { get; set; } = string.Empty;

    [Range(1, 100000, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; } = 1;

    [Range(0, 99999999.999, ErrorMessage = "Unit weight cannot be negative.")]
    public decimal UnitWeight { get; set; }
}

public class DeliveryStatusApiRequest
{
    public DeliveryStatus Status { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public class DeliveryCancelApiRequest
{
    [Required, StringLength(500)]
    public string Reason { get; set; } = string.Empty;
}

public class DeliveryApiResponse
{
    public int DeliveryId { get; set; }
    public int CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public string PickupAddress { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public decimal DurationHours { get; set; }
    public decimal RequiredCapacity { get; set; }
    public DeliveryPriority Priority { get; set; }
    public DeliveryStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
}

public class DeliveryApiDetails : DeliveryApiResponse
{
    public List<DeliveryItemApiResponse> Items { get; set; } = new();
    public DeliveryAssignmentApiResponse? Assignment { get; set; }
    public List<DeliveryHistoryApiResponse> History { get; set; } = new();
}

public class DeliveryItemApiResponse
{
    public int DeliveryItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitWeight { get; set; }
}

public class DeliveryAssignmentApiResponse
{
    public int AssignmentId { get; set; }
    public int VehicleId { get; set; }
    public string? VehiclePlate { get; set; }
    public int DriverId { get; set; }
    public string? DriverName { get; set; }
    public AssignmentStatus Status { get; set; }
    public DateTime AssignedAt { get; set; }
}

public class DeliveryHistoryApiResponse
{
    public DeliveryStatus? PreviousStatus { get; set; }
    public DeliveryStatus NewStatus { get; set; }
    public DateTime ChangedAt { get; set; }
    public string? Notes { get; set; }
}
