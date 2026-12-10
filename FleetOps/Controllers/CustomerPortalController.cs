using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Portal;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.Customer)]
[Route("customer")]
public class CustomerPortalController : Controller
{
    private readonly ICustomerPortalService _portal;

    public CustomerPortalController(ICustomerPortalService portal, UserManager<ApplicationUser> users)
    {
        _portal = portal;
    }

    private async Task<(Customer? customer, string userId)> GetCustomerAsync()
    {
        var user = await _users.GetUserAsync(User);
        if (user == null) return (null, string.Empty);
        return (await _portal.GetCustomerAsync(user.Id, user.Email), user.Id);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return View("NotLinked");

        return View(await _portal.GetDashboardAsync(customer));
    }

    [HttpGet("deliveries")]
    public async Task<IActionResult> Deliveries(DeliveryStatus? status)
    {
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return View("NotLinked");

        ViewData["Status"] = status;

        return View(await _portal.GetDeliveriesAsync(
            customer.CustomerId, status));
    }

    [HttpGet("deliveries/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return View("NotLinked");

        var delivery = await _portal.GetDeliveryAsync(customer.CustomerId, id);
        if (delivery == null) return NotFound();   // someone else's delivery looks the same as a missing one

        return View(delivery);
    }

    [HttpGet("request")]
    public async Task<IActionResult> RequestDelivery()
    {
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return View("NotLinked");

        return View(new RequestDeliveryViewModel
        {
            PickupAddress = customer.Address,
            ScheduledDate = DateTime.Today.AddDays(1).AddHours(9)
        });
    }

    [HttpPost("request")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestDelivery(RequestDeliveryViewModel model)
    {
        var (customer, userId) = await GetCustomerAsync();
        if (customer == null) return View("NotLinked");

        if (model.ScheduledDate.HasValue && model.ScheduledDate.Value < DateTime.Now.AddMinutes(-5))
            ModelState.AddModelError(nameof(model.ScheduledDate), "The pickup time cannot be in the past.");

        if (!ModelState.IsValid) return View(model);

        var id = await _portal.RequestDeliveryAsync(customer, model, userId);
        TempData["Success"] = "Your delivery request was sent. We will assign a driver soon.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet("request")]
    public async Task<IActionResult> RequestDelivery()
    {
        var customer = await GetCurrentCustomerAsync();

        if (customer == null)
            return View("NotLinked");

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
        var customer = await GetCurrentCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        if (model.ScheduledDate.HasValue &&
            model.ScheduledDate.Value < DateTime.Now.AddMinutes(-5))
        {
            ModelState.AddModelError(
                nameof(model.ScheduledDate),
                "The pickup time cannot be in the past.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var id = await _portal.RequestDeliveryAsync(
            customer, model, userId);

        TempData["Success"] =
            "Your delivery request was sent. We will assign a driver soon.";

        return RedirectToAction(nameof(Details), new { id });
    }
}
