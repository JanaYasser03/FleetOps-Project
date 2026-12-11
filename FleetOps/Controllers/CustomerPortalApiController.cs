using System.Security.Claims;
using FleetOps.Helpers;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Portal;
using FleetOps.ViewModels;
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

    public CustomerPortalApiController(ICustomerPortalService portal, UserManager<ApplicationUser> users)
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
        return Ok(new CustomerDashboardResponse
        {
            CustomerName = vm.Customer.FullName,
            Active = vm.Active,
            Delivered = vm.Delivered,
            Cancelled = vm.Cancelled,
            Total = vm.Total,
            Current = vm.Current == null ? null : new CurrentDeliveryResponse
            {
                Delivery = DeliverySummary.From(vm.Current),
                ProgressStep = DeliveryDisplay.Step(vm.Current.Status),
                DriverName = vm.CurrentAssignment?.Driver?.FullName,
                Vehicle = vm.CurrentAssignment?.Vehicle?.PlateNumber
            },
            Recent = vm.Recent.Select(DeliverySummary.From).ToList()
        });
    }

    /// <summary>All of my deliveries, newest first.</summary>
    [HttpGet("deliveries")]
    [ProducesResponseType(typeof(List<DeliverySummary>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDeliveries(DeliveryStatus? status)
    {
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return NotLinked();

        var list = await _portal.GetDeliveriesAsync(customer.CustomerId, status);
        return Ok(list.Select(DeliverySummary.From).ToList());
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
                .Select(h => new HistoryResponse { Status = h.NewStatus.ToString(), At = h.ChangedAt }).ToList()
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
}

public class DeliverySummary
{
    public int DeliveryId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string PickupAddress { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    public static DeliverySummary From(Delivery d) => new()
    {
        DeliveryId = d.DeliveryId,
        Number = DeliveryDisplay.Number(d.DeliveryId),
        PickupAddress = d.PickupAddress,
        DeliveryAddress = d.DeliveryAddress,
        ScheduledDate = d.ScheduledDate,
        Priority = d.Priority.ToString(),
        Status = d.Status.ToString()
    };
}

public class CustomerDashboardResponse
{
    public string CustomerName { get; set; } = string.Empty;
    public int Active { get; set; }
    public int Delivered { get; set; }
    public int Cancelled { get; set; }
    public int Total { get; set; }
    public CurrentDeliveryResponse? Current { get; set; }
    public List<DeliverySummary> Recent { get; set; } = new();
}

public class CurrentDeliveryResponse
{
    public DeliverySummary Delivery { get; set; } = null!;
    /// <summary>0 = Pending, 1 = Assigned, 2 = In transit, 3 = Delivered.</summary>
    public int ProgressStep { get; set; }
    public string? DriverName { get; set; }
    public string? Vehicle { get; set; }
}

public class CustomerDeliveryDetail
{
    public DeliverySummary Delivery { get; set; } = null!;
    public string? DriverName { get; set; }
    public string? Vehicle { get; set; }
    public List<ItemResponse> Items { get; set; } = new();
    public List<HistoryResponse> History { get; set; } = new();
}

public class ItemResponse
{
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal WeightKg { get; set; }
}

public class HistoryResponse
{
    public string Status { get; set; } = string.Empty;
    public DateTime At { get; set; }
}
