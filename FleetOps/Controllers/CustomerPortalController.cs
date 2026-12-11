using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Deliveries;
using FleetOps.Services.Portal;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.Customer)]
[Route("customer")]
public class CustomerPortalController : Controller
{
    private const string PendingRequestKey = "PendingDeliveryRequest";

    private readonly ICustomerPortalService _portal;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IDeliveryPricing _pricing;

    public CustomerPortalController(
        ICustomerPortalService portal,
        UserManager<ApplicationUser> users,
        IDeliveryPricing pricing)
    {
        _portal = portal;
        _users = users;
        _pricing = pricing;
    }

    private async Task<(Customer? customer, string userId)> GetCustomerAsync()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return (null, string.Empty);
        return (await _portal.GetCustomerAsync(user), user.Id);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var (customer, _) = await GetCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        return View(await _portal.GetDashboardAsync(customer));
    }

    [HttpGet("deliveries")]
    public async Task<IActionResult> Deliveries(DeliveryStatus? status)
    {
        var (customer, _) = await GetCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        ViewData["Status"] = status;

        return View(await _portal.GetDeliveriesAsync(
            customer.CustomerId, status));
    }

    [HttpGet("deliveries/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var (customer, _) = await GetCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        var delivery = await _portal.GetDeliveryAsync(
            customer.CustomerId, id);

        if (delivery == null)
            return NotFound();

        return View(delivery);
    }

    [HttpGet("request")]
    public async Task<IActionResult> RequestDelivery()
    {
        var (customer, _) = await GetCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        ViewData["Governorates"] = _pricing.Governorates;

        return View(new RequestDeliveryViewModel
        {
            PickupAddress = customer.Address,
            ScheduledDate = DateTime.Today.AddDays(1).AddHours(9)
        });
    }

    [HttpPost("request")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestDelivery(
        RequestDeliveryViewModel model)
    {
        var (customer, userId) = await GetCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        if (model.ScheduledDate.HasValue &&
            model.ScheduledDate.Value < DateTime.Now.AddMinutes(-5))
        {
            ModelState.AddModelError(
                nameof(model.ScheduledDate),
                "The pickup time cannot be in the past.");
        }

        if (_pricing.PriceFor(model.Governorate) == null)
        {
            ModelState.AddModelError(
                nameof(model.Governorate),
                "Choose a governorate so we can price the delivery.");
        }

        if (!ModelState.IsValid)
        {
            ViewData["Governorates"] = _pricing.Governorates;
            return View(model);
        }

        // Nothing is created yet: the customer pays first, on the next page.
        TempData[PendingRequestKey] = JsonSerializer.Serialize(model);

        return RedirectToAction(nameof(ConfirmRequest));
    }

    // The customer sees the price and pays; only then does the delivery become a real order.

    [HttpGet("request/pay")]
    public async Task<IActionResult> ConfirmRequest()
    {
        var (customer, _) = await GetCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        var request = ReadPendingRequest();

        if (request == null)
        {
            TempData["Error"] = "Your request form expired. Please fill it in again.";
            return RedirectToAction(nameof(RequestDelivery));
        }

        // Keep it so the POST below can read the same request.
        TempData.Keep(PendingRequestKey);

        return View(new ConfirmRequestViewModel
        {
            Request = request,
            Price = _pricing.PriceFor(request.Governorate) ?? 0m
        });
    }

    [HttpPost("request/pay")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmRequest(ConfirmRequestViewModel model)
    {
        var (customer, userId) = await GetCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        var request = ReadPendingRequest();

        if (request == null)
        {
            TempData["Error"] = "Your request form expired. Please fill it in again.";
            return RedirectToAction(nameof(RequestDelivery));
        }

        var id = await _portal.SubmitPaidRequestAsync(
            customer, request, model.Method, userId);

        if (id == null)
        {
            TempData["Error"] = "We could not price this delivery. Please check the governorate and try again.";
            return RedirectToAction(nameof(RequestDelivery));
        }

        TempData["Success"] = "Payment received. Your delivery request is now with the team.";

        return RedirectToAction(nameof(Details), new { id });
    }

    private RequestDeliveryViewModel? ReadPendingRequest()
    {
        if (TempData[PendingRequestKey] is not string json)
            return null;

        try
        {
            return JsonSerializer.Deserialize<RequestDeliveryViewModel>(json);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // CUSTOMER PAYMENTS

    [HttpGet("deliveries/{id:int}/pay")]
    public async Task<IActionResult> Pay(int id)
    {
        var (customer, _) = await GetCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        var delivery = await _portal.GetDeliveryAsync(
            customer.CustomerId, id);

        if (delivery == null)
            return NotFound();

        if (!delivery.TotalPrice.HasValue ||
            delivery.TotalPrice.Value <= 0)
        {
            TempData["Error"] =
                "The delivery price has not been calculated yet.";

            return RedirectToAction(nameof(Details), new { id });
        }

        return View(new CustomerPaymentViewModel
        {
            DeliveryId = delivery.DeliveryId,
            Amount = delivery.TotalPrice.Value
        });
    }

    [HttpPost("deliveries/{id:int}/pay")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Pay(
        int id,
        CustomerPaymentViewModel model)
    {
        var (customer, userId) = await GetCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        var delivery = await _portal.GetDeliveryAsync(
            customer.CustomerId, id);

        if (delivery == null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            model.DeliveryId = id;
            model.Amount = delivery.TotalPrice ?? 0;
            return View(model);
        }

        var success = await _portal.SubmitPaymentAsync(
            customer.CustomerId,
            id,
            model.Method,
            userId);

        if (!success)
        {
            TempData["Error"] =
                "Payment could not be submitted. Check whether a payment already exists.";

            return RedirectToAction(nameof(Pay), new { id });
        }

        TempData["Success"] =
            "Your payment request was submitted successfully and is awaiting verification.";

        return RedirectToAction(nameof(PaymentHistory));
    }

    [HttpGet("payments")]
    public async Task<IActionResult> PaymentHistory()
    {
        var (customer, _) = await GetCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        var payments = await _portal.GetCustomerPaymentsAsync(
            customer.CustomerId);

        return View(payments);
    }

    [HttpGet("payments/{id:int}")]
    public async Task<IActionResult> PaymentDetails(int id)
    {
        var (customer, _) = await GetCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        var payment = await _portal.GetCustomerPaymentAsync(
            customer.CustomerId, id);

        if (payment == null)
            return NotFound();

        return View(payment);
    }
}
