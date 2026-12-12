using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Deliveries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FleetOps.Controllers.Api;

/// <summary>Delivery payment records.</summary>
[ApiController]
[Route("api/payments")]
[Produces("application/json")]
[Authorize(Roles = FleetRoles.StaffRoles)]
public class PaymentsApiController : ControllerBase
{
    private readonly IPaymentService _payments;

    public PaymentsApiController(IPaymentService payments) => _payments = payments;

    /// <summary>List all payments, newest first. Optional filters by delivery or status.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<PaymentResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<PaymentResponse>>> GetAll(int? deliveryId, PaymentStatus? status)
    {
        var list = await _payments.GetAllAsync(deliveryId, status);
        return list.Select(ToResponse).ToList();
    }

    /// <summary>Get a single payment record by ID.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PaymentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentResponse>> Get(int id)
    {
        var payment = await _payments.GetByIdAsync(id);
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
        if (!await _payments.DeliveryExistsAsync(input.DeliveryId))
            ModelState.AddModelError(nameof(PaymentRequest.DeliveryId), "Delivery not found.");

        if (await _payments.HasLivePaymentAsync(input.DeliveryId))
            ModelState.AddModelError(nameof(PaymentRequest.DeliveryId),
                "This delivery already has a payment. Edit the existing payment instead of adding another one.");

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

        var created = await _payments.CreateAsync(payment);
        return CreatedAtAction(nameof(Get), new { id = created.PaymentId }, ToResponse(created));
    }

    /// <summary>Update an existing payment record (Admin only).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = FleetRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, PaymentRequest input)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var (found, deliveryFound) = await _payments.UpdateAsync(
            id, input.DeliveryId, input.Amount, input.Method, input.Status,
            input.PaymentDate, input.TransactionReference, input.Notes, userId);

        if (!found) return NotFound();

        if (!deliveryFound)
        {
            ModelState.AddModelError(nameof(PaymentRequest.DeliveryId), "Delivery not found.");
            return ValidationProblem(ModelState);
        }

        return NoContent();
    }

    /// <summary>
    /// Delete a payment record (Admin only). A payment can only be removed while its delivery is
    /// still Pending: deleting the payment of a confirmed, assigned or delivered order would leave
    /// that order without the payment that confirms it.
    /// </summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = FleetRoles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var (found, conflictMessage) = await _payments.DeleteAsync(id, userId);

        if (!found) return NotFound();
        if (conflictMessage is not null) return Conflict(new { message = conflictMessage });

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
