using FleetOps.Business.Dtos;
using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Helpers;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Portal;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

/// <summary>API twin of the customer dashboard. A customer only sees their own deliveries.</summary>
[ApiController]
[Route("api/customer")]
[Authorize(Roles = FleetRoles.Customer)]
public class CustomerPortalApiController : ControllerBase
{
    private readonly ICustomerPortalService _portal;
    private readonly UserManager<ApplicationUser> _users;

    public CustomerPortalApiController(
        ICustomerPortalService portal,
        UserManager<ApplicationUser> users)
    {
        _portal = portal;
        _users = users;
    }

    private async Task<(Customer? customer, string userId)> GetCustomerAsync()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return (null, string.Empty);
        return (await _portal.GetCustomerAsync(user), user.Id);
    }

    private ObjectResult NotLinked() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "This account is not linked to a customer record.");

    /// <summary>Dashboard data: stat cards, current delivery and the last 10 deliveries.</summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(CustomerDashboardResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Dashboard()
    {
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return NotLinked();

        var vm = await _portal.GetDashboardAsync(customer);

        // Same rule as the deliveries list: a delivery counts as paid when a payment exists for it.
        var shown = vm.Recent.Select(d => d.DeliveryId).ToList();
        if (vm.Current != null) shown.Add(vm.Current.DeliveryId);

        var paidSet = await _portal.GetPaidOrPendingDeliveryIdsAsync(shown);

        DeliverySummary Summary(Delivery d)
        {
            var s = DeliverySummary.From(d);
            s.HasPayment = paidSet.Contains(d.DeliveryId);
            return s;
        }

        return Ok(new CustomerDashboardResponse
        {
            CustomerName = vm.Customer.FullName,
            Active = vm.Active,
            Delivered = vm.Delivered,
            Cancelled = vm.Cancelled,
            Total = vm.Total,
            Current = vm.Current == null ? null : new CurrentDeliveryResponse
            {
                Delivery = Summary(vm.Current),
                ProgressStep = DeliveryDisplay.Step(vm.Current.Status),
                DriverName = vm.CurrentAssignment?.Driver?.FullName,
                Vehicle = vm.CurrentAssignment?.Vehicle?.PlateNumber
            },
            Recent = vm.Recent.Select(Summary).ToList()
        });
    }

    /// <summary>Lists all of the customer's deliveries, newest first.</summary>
    [HttpGet("deliveries")]
    [ProducesResponseType(typeof(List<DeliverySummary>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDeliveries(DeliveryStatus? status)
    {
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return NotLinked();

        var list = await _portal.GetDeliveriesAsync(customer.CustomerId, status);
        var ids = list.Select(d => d.DeliveryId).ToList();
        var hasPaymentSet = await _portal.GetPaidOrPendingDeliveryIdsAsync(ids);

        return Ok(list.Select(d =>
        {
            var s = DeliverySummary.From(d);
            s.HasPayment = hasPaymentSet.Contains(d.DeliveryId);
            return s;
        }).ToList());
    }

    /// <summary>One of my deliveries, with items and status history.</summary>
    [HttpGet("deliveries/{id:int}")]
    [ProducesResponseType(typeof(CustomerDeliveryDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDelivery(int id)
    {
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return NotLinked();

        var d = await _portal.GetDeliveryAsync(customer.CustomerId, id);
        if (d == null) return NotFound();

        var active = d.Assignments.OrderByDescending(a => a.AssignedAt).FirstOrDefault(a =>
            a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress);

        return Ok(new CustomerDeliveryDetail
        {
            Delivery = DeliverySummary.From(d),
            DriverName = active?.Driver?.FullName,
            Vehicle = active?.Vehicle?.PlateNumber,
            Items = d.Items.Select(i => new ItemResponse { Name = i.ItemName, Quantity = i.Quantity, WeightKg = i.UnitWeight * i.Quantity }).ToList(),
            History = d.StatusHistory.OrderBy(h => h.ChangedAt)
                .Select(h => new HistoryResponse { Status = h.NewStatus.ToString(), At = h.ChangedAt, Notes = h.Notes }).ToList()
        });
    }

    /// <summary>
    /// Request a new delivery. The request is paid as it is created, because a delivery is only
    /// accepted once it is paid for; pass the payment method in the query string (default Cash).
    /// </summary>
    [HttpPost("deliveries")]
    [ProducesResponseType(typeof(DeliverySummary), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RequestDelivery(
        CustomerDeliveryRequest model,
        [FromQuery] PaymentMethod method = PaymentMethod.Cash)
    {
        var (customer, userId) = await GetCustomerAsync();
        if (customer == null) return NotLinked();

        if (model.ScheduledDate.HasValue && model.ScheduledDate.Value < DateTime.Now.AddMinutes(-5))
            ModelState.AddModelError(nameof(model.ScheduledDate), "The pickup time cannot be in the past.");
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var id = await _portal.SubmitPaidRequestAsync(customer, model, method, userId);

        if (id == null)
        {
            ModelState.AddModelError(nameof(model.Governorate), "This governorate has no price, so the delivery cannot be accepted.");
            return ValidationProblem(ModelState);
        }
        var created = await _portal.GetDeliveryAsync(customer.CustomerId, id.Value);
        return CreatedAtAction(nameof(GetDelivery), new { id = id.Value }, DeliverySummary.From(created!));
    }

    /// <summary>Updates a customer's Pending delivery.</summary>
    [HttpPut("deliveries/{id:int}")]
    [ProducesResponseType(typeof(DeliverySummary), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdatePendingDelivery(int id, CustomerDeliveryRequest model)
    {
        var (customer, userId) = await GetCustomerAsync();
        if (customer == null) return NotLinked();

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var (found, conflictMessage, governorateError, updated) =
            await _portal.UpdatePendingDeliveryAsync(customer.CustomerId, id, model, userId ?? string.Empty);

        if (!found) return NotFound();
        if (conflictMessage != null) return Conflict(new { message = conflictMessage });
        if (governorateError != null)
        {
            ModelState.AddModelError(nameof(model.Governorate), governorateError);
            return ValidationProblem(ModelState);
        }

        return Ok(DeliverySummary.From(updated!));
    }

    /// <summary>Deletes a customer's Pending delivery.</summary>
    /// <summary>
    /// Cancels one of the customer's own deliveries while it is still Pending. Allowed whether or not
    /// the delivery is paid, because a customer request is paid the moment it is created; the paid
    /// amount comes back as RefundAmount so the customer and the office know what has to be refunded.
    /// </summary>
    [HttpPost("deliveries/{id:int}/cancel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CancelDelivery(int id)
    {
        var (customer, userId) = await GetCustomerAsync();
        if (customer == null) return NotLinked();

        var (found, conflictMessage, refund) = await _portal.CancelPendingDeliveryAsync(
            customer.CustomerId, id, userId ?? string.Empty);

        if (!found) return NotFound();
        if (conflictMessage != null) return Conflict(new { message = conflictMessage });

        return Ok(new
        {
            message = refund > 0
                ? $"Delivery cancelled. {refund:0.##} EGP will be refunded by the office."
                : "Delivery cancelled.",
            refundAmount = refund
        });
    }

    /// <summary>Lists all payments belonging to the logged-in customer.</summary>
    [HttpGet("payments")]
    [ProducesResponseType(typeof(List<CustomerPaymentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPayments()
    {
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return NotLinked();

        var payments = await _portal.GetCustomerPaymentsAsync(customer.CustomerId);
        var list = payments.Select(p => new CustomerPaymentDto
        {
            PaymentId = p.PaymentId,
            DeliveryId = p.DeliveryId,
            Amount = p.Amount,
            Method = p.Method.ToString(),
            Status = p.Status.ToString(),
            PaymentDate = p.PaymentDate,
            TransactionReference = p.TransactionReference,
            Notes = p.Notes
        }).ToList();

        return Ok(list);
    }

    /// <summary>Submits a payment for one of the customer's deliveries.</summary>
    [HttpPost("deliveries/{id:int}/pay")]
    [ProducesResponseType(typeof(CustomerPaymentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PayDelivery(int id, CustomerPayRequest input)
    {
        var (customer, userId) = await GetCustomerAsync();
        if (customer == null) return NotLinked();

        var delivery = await _portal.GetDeliveryAsync(customer.CustomerId, id);
        if (delivery == null) return NotFound();

        if (!delivery.TotalPrice.HasValue || delivery.TotalPrice.Value <= 0)
            return BadRequest(new { message = "The delivery price has not been calculated yet." });

        if (input.Method == PaymentMethod.Card)
            return BadRequest(new { message = "Card payments are not processed online yet. Choose cash or bank transfer." });

        var success = await _portal.SubmitPaymentAsync(customer.CustomerId, id, input.Method, userId);
        if (!success)
            return Conflict(new { message = "Payment could not be submitted. A payment already exists or the delivery is cancelled." });

        var payment = await _portal.GetLatestPaymentForDeliveryAsync(id);
        return StatusCode(StatusCodes.Status201Created, new CustomerPaymentDto
        {
            PaymentId = payment!.PaymentId,
            DeliveryId = payment.DeliveryId,
            Amount = payment.Amount,
            Method = payment.Method.ToString(),
            Status = payment.Status.ToString(),
            PaymentDate = payment.PaymentDate,
            TransactionReference = payment.TransactionReference,
            Notes = payment.Notes
        });
    }
}
