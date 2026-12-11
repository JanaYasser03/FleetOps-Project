using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers.Api;

/// <summary>Delivery payment records.</summary>
[ApiController]
[Route("api/payments")]
[Produces("application/json")]
[Authorize(Roles = FleetRoles.StaffRoles)]
public class PaymentsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public PaymentsApiController(ApplicationDbContext db) => _db = db;

    /// <summary>List all payments, newest first. Optional filters by delivery or status.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<PaymentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PaymentResponse>>> GetAll(int? deliveryId, PaymentStatus? status)
    {
        var query = _db.Payments.AsNoTracking()
            .Include(p => p.Delivery)
                .ThenInclude(d => d!.Customer)
            .AsQueryable();

        if (deliveryId.HasValue)
            query = query.Where(p => p.DeliveryId == deliveryId.Value);

        if (status.HasValue)
            query = query.Where(p => p.Status == status.Value);

        var list = await query
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.PaymentId)
            .ToListAsync();

        return list.Select(ToResponse).ToList();
    }

    /// <summary>Get a single payment record by ID.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentResponse>> Get(int id)
    {
        var payment = await _db.Payments.AsNoTracking()
            .Include(p => p.Delivery)
                .ThenInclude(d => d!.Customer)
            .FirstOrDefaultAsync(p => p.PaymentId == id);

        if (payment is null) return NotFound();
        return ToResponse(payment);
    }

    /// <summary>Record a new payment (Admin only).</summary>
    [HttpPost]
    [Authorize(Roles = FleetRoles.Admin)]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PaymentResponse>> Create(PaymentRequest input)
    {
        if (!await _db.Deliveries.AnyAsync(d => d.DeliveryId == input.DeliveryId))
            ModelState.AddModelError(nameof(PaymentRequest.DeliveryId), "Delivery not found.");

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var payment = new Payment
        {
            DeliveryId = input.DeliveryId,
            Amount = input.Amount,
            Method = input.Method,
            Status = input.Status,
            PaymentDate = input.PaymentDate ?? DateTime.UtcNow,
            TransactionReference = input.TransactionReference?.Trim(),
            Notes = input.Notes?.Trim(),
            RecordedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!
        };

        _db.Payments.Add(payment);
        await _db.SaveChangesAsync();

        var created = await _db.Payments.AsNoTracking()
            .Include(p => p.Delivery)
                .ThenInclude(d => d!.Customer)
            .FirstAsync(p => p.PaymentId == payment.PaymentId);

        return CreatedAtAction(nameof(Get), new { id = payment.PaymentId }, ToResponse(created));
    }

    /// <summary>Update an existing payment record (Admin only).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = FleetRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, PaymentRequest input)
    {
        var payment = await _db.Payments.FindAsync(id);
        if (payment is null) return NotFound();

        if (!await _db.Deliveries.AnyAsync(d => d.DeliveryId == input.DeliveryId))
            ModelState.AddModelError(nameof(PaymentRequest.DeliveryId), "Delivery not found.");

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        payment.DeliveryId = input.DeliveryId;
        payment.Amount = input.Amount;
        payment.Method = input.Method;
        payment.Status = input.Status;
        payment.PaymentDate = input.PaymentDate ?? payment.PaymentDate;
        payment.TransactionReference = input.TransactionReference?.Trim();
        payment.Notes = input.Notes?.Trim();

        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Delete a payment record (Admin only).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = FleetRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var payment = await _db.Payments.FindAsync(id);
        if (payment is null) return NotFound();

        _db.Payments.Remove(payment);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static PaymentResponse ToResponse(Payment p) => new()
    {
        PaymentId = p.PaymentId,
        DeliveryId = p.DeliveryId,
        CustomerName = p.Delivery?.Customer?.FullName,
        Amount = p.Amount,
        Method = p.Method,
        Status = p.Status,
        PaymentDate = p.PaymentDate,
        TransactionReference = p.TransactionReference,
        Notes = p.Notes,
        RecordedByUserId = p.RecordedByUserId
    };
}

public class PaymentRequest
{
    [Range(1, int.MaxValue)]
    public int DeliveryId { get; set; }

    [Range(0.01, 99999999.99)]
    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public DateTime? PaymentDate { get; set; }

    [StringLength(150)]
    public string? TransactionReference { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public class PaymentResponse
{
    public int PaymentId { get; set; }
    public int DeliveryId { get; set; }
    public string? CustomerName { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; }
    public DateTime PaymentDate { get; set; }
    public string? TransactionReference { get; set; }
    public string? Notes { get; set; }
    public string RecordedByUserId { get; set; } = string.Empty;
}
