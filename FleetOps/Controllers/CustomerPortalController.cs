using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Portal;
using FleetOps.ViewModels;
using FleetOps.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.Customer)]
[Route("customer")]
public class CustomerPortalController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ICustomerPortalService _portal;

    public CustomerPortalController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ICustomerPortalService portal)
    {
        _context = context;
        _userManager = userManager;
        _portal = portal;
    }

    private async Task<Customer?> GetCurrentCustomerAsync()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return null;

        return await _portal.GetCustomerAsync(user.Id, user.Email);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var customer = await GetCurrentCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        return View(await _portal.GetDashboardAsync(customer));
    }

    // CUSTOMER DELIVERY LIST

    [HttpGet("deliveries")]
    public async Task<IActionResult> Deliveries(DeliveryStatus? status)
    {
        var customer = await GetCurrentCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        ViewData["Status"] = status;

        return View(await _portal.GetDeliveriesAsync(
            customer.CustomerId, status));
    }

    [HttpGet("deliveries/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        var customer = await GetCurrentCustomerAsync();

        if (customer == null)
            return View("NotLinked");

        var delivery = await _portal.GetDeliveryAsync(
            customer.CustomerId, id);

        if (delivery == null)
            return NotFound();

        return View(delivery);
    }

    [HttpGet("create")]
    public IActionResult Create()
    {
        return View(new CustomerDeliveryRequestViewModel());
    }

    [HttpPost("create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CustomerDeliveryRequestViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var customer = await GetCurrentCustomerAsync();

        if (customer == null)
            return NotFound("Customer profile not found.");

        if (model.ScheduledDate.Date < DateTime.Today)
        {
            ModelState.AddModelError(
                nameof(model.ScheduledDate),
                "Scheduled date cannot be in the past.");

            return View(model);
        }

        var userId = _userManager.GetUserId(User);

        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var delivery = new Delivery
        {
            CustomerId = customer.CustomerId,
            CreatedByUserId = userId,
            PickupAddress = model.PickupAddress,
            DeliveryAddress = model.DeliveryAddress,
            ScheduledDate = model.ScheduledDate,
            DurationHours = model.DurationHours,
            RequiredCapacity = model.RequiredCapacity,
            Priority = model.Priority,
            Status = DeliveryStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _context.Deliveries.Add(delivery);

        await _context.SaveChangesAsync();

        _context.DeliveryStatusHistories.Add(
            new DeliveryStatusHistory
            {
                DeliveryId = delivery.DeliveryId,
                ChangedByUserId = userId,
                PreviousStatus = null,
                NewStatus = DeliveryStatus.Pending,
                ChangedAt = DateTime.UtcNow,
                Notes = "Delivery request submitted by customer."
            });

        await _context.SaveChangesAsync();

        TempData["Success"] =
            "Your delivery request has been submitted.";

        return RedirectToAction(nameof(Index));
    }

    [HttpGet("track/{id:int}")]
    public async Task<IActionResult> Track(int id)
    {
        var customer = await GetCurrentCustomerAsync();

        if (customer == null)
            return NotFound("Customer profile not found.");

        var delivery = await _context.Deliveries
            .Include(d => d.StatusHistory)
            .FirstOrDefaultAsync(d =>
                d.DeliveryId == id &&
                d.CustomerId == customer.CustomerId);

        if (delivery == null)
            return NotFound();

        var timeline = delivery.StatusHistory
            .OrderBy(h => h.ChangedAt)
            .ToList();

        return View(timeline);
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

