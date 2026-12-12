using FleetOps.Data;
using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Helpers;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Deliveries;
using FleetOps.Services.Portal;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FleetOps.Controllers.Api;

/// <summary>API twin of the customer dashboard. A customer only sees their own deliveries.</summary>
[ApiController]
[Route("api/customer")]
[Authorize(Roles = FleetRoles.Customer)]
public class CustomerPortalApiController : ControllerBase
{
    private readonly ICustomerPortalService _portal;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ApplicationDbContext _db;
    private readonly IDeliveryPricing _pricing;

    public CustomerPortalApiController(
        ICustomerPortalService portal,
        UserManager<ApplicationUser> users,
        ApplicationDbContext db,
        IDeliveryPricing pricing)
    {
        _portal = portal;
        _users = users;
        _db = db;
        _pricing = pricing;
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

        var paidIds = await _db.Payments.AsNoTracking()
            .Where(p => shown.Contains(p.DeliveryId)
                     && (p.Status == PaymentStatus.Paid || p.Status == PaymentStatus.Pending))
            .Select(p => p.DeliveryId)
            .Distinct()
            .ToListAsync();
        var paidSet = paidIds.ToHashSet();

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
        var paidOrPendingIds = await _db.Payments.AsNoTracking()
            .Where(p => ids.Contains(p.DeliveryId) && (p.Status == PaymentStatus.Paid || p.Status == PaymentStatus.Pending))
            .Select(p => p.DeliveryId)
            .Distinct()
            .ToListAsync();
        var hasPaymentSet = paidOrPendingIds.ToHashSet();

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
        RequestDeliveryViewModel model,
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
    public async Task<IActionResult> UpdatePendingDelivery(int id, RequestDeliveryViewModel model)
    {
        var (customer, userId) = await GetCustomerAsync();
        if (customer == null) return NotLinked();

        var delivery = await _db.Deliveries
            .Include(d => d.Items)
            .FirstOrDefaultAsync(d => d.DeliveryId == id && d.CustomerId == customer.CustomerId);

        if (delivery == null) return NotFound();
        if (delivery.Status != DeliveryStatus.Pending)
            return Conflict(new { message = "Only pending deliveries can be edited." });

        var alreadyPaid = await _db.Payments.AnyAsync(p =>
            p.DeliveryId == id && (p.Status == PaymentStatus.Paid || p.Status == PaymentStatus.Pending));

        if (alreadyPaid)
            return Conflict(new { message = "This delivery is already paid, so it can no longer be changed. Ask the office to change it for you." });

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var oldPrice = delivery.TotalPrice;
        var oldGovernorate = delivery.Governorate;

        delivery.PickupAddress = model.PickupAddress.Trim();
        delivery.DeliveryAddress = model.DeliveryAddress.Trim();
        if (model.ScheduledDate.HasValue) delivery.ScheduledDate = model.ScheduledDate.Value;
        delivery.Priority = model.Priority;
        delivery.Governorate = model.Governorate.Trim();
        var totalWeight = model.TotalWeight ?? 1m;
        delivery.RequiredCapacity = totalWeight;

        var newPrice = _pricing.PriceFor(delivery);
        if (newPrice == null)
        {
            ModelState.AddModelError(nameof(model.Governorate), "This governorate has no price.");
            return ValidationProblem(ModelState);
        }
        delivery.TotalPrice = newPrice;

        var unitWeight = model.Quantity > 0 ? totalWeight / model.Quantity : totalWeight;
        var firstItem = delivery.Items.FirstOrDefault();
        if (firstItem != null)
        {
            firstItem.ItemName = model.ItemName.Trim();
            firstItem.Quantity = model.Quantity;
            firstItem.UnitWeight = unitWeight;
        }
        else
        {
            delivery.Items.Add(new DeliveryItem
            {
                ItemName = model.ItemName.Trim(),
                Quantity = model.Quantity,
                UnitWeight = unitWeight
            });
        }

        if (oldPrice != delivery.TotalPrice || !string.Equals(oldGovernorate, delivery.Governorate, StringComparison.OrdinalIgnoreCase))
        {
            DeliveryTimeline.Note(_db, delivery, userId ?? string.Empty,
                $"Price changed from {oldPrice:0.##} EGP ({oldGovernorate}) to {delivery.TotalPrice:0.##} EGP ({delivery.Governorate}).");
        }

        await _db.SaveChangesAsync();
        return Ok(DeliverySummary.From(delivery));
    }

    /// <summary>Deletes a customer's Pending delivery.</summary>
    [HttpDelete("deliveries/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeletePendingDelivery(int id)
    {
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return NotLinked();

        var delivery = await _db.Deliveries
            .Include(d => d.Items)
            .Include(d => d.StatusHistory)
            .FirstOrDefaultAsync(d => d.DeliveryId == id && d.CustomerId == customer.CustomerId);

        if (delivery == null) return NotFound();
        if (delivery.Status != DeliveryStatus.Pending)
            return Conflict(new { message = "Only pending deliveries can be deleted." });

        var payments = await _db.Payments.Where(p => p.DeliveryId == id).ToListAsync();

        if (payments.Any(p => p.Status == PaymentStatus.Paid || p.Status == PaymentStatus.Pending))
            return Conflict(new { message = "This delivery is already paid, so it cannot be deleted. Ask the office for a refund." });
        _db.Payments.RemoveRange(payments);
        _db.DeliveryItems.RemoveRange(delivery.Items);
        _db.DeliveryStatusHistories.RemoveRange(delivery.StatusHistory);
        _db.Deliveries.Remove(delivery);
        await _db.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>Lists all payments belonging to the logged-in customer.</summary>
    [HttpGet("payments")]
    [ProducesResponseType(typeof(List<CustomerPaymentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPayments()
    {
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return NotLinked();

        var list = await _db.Payments.AsNoTracking()
            .Include(p => p.Delivery)
            .Where(p => p.Delivery != null && p.Delivery.CustomerId == customer.CustomerId)
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.PaymentId)
            .Select(p => new CustomerPaymentDto
            {
                PaymentId = p.PaymentId,
                DeliveryId = p.DeliveryId,
                Amount = p.Amount,
                Method = p.Method.ToString(),
                Status = p.Status.ToString(),
                PaymentDate = p.PaymentDate,
                TransactionReference = p.TransactionReference,
                Notes = p.Notes
            })
            .ToListAsync();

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

        var payment = await _db.Payments.AsNoTracking()
            .Where(p => p.DeliveryId == id)
            .OrderByDescending(p => p.PaymentId)
            .FirstAsync();

        return StatusCode(StatusCodes.Status201Created, new CustomerPaymentDto
        {
            PaymentId = payment.PaymentId,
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
