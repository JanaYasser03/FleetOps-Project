using FleetOps.Constants;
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

/// <summary>Customer dashboard. A customer only ever sees deliveries that belong to their own customer record.</summary>
[Authorize(Roles = FleetRoles.Customer)]
[Route("customer")]
public class CustomerPortalController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ICustomerPortalService _portal;
    private readonly UserManager<ApplicationUser> _users;

    public CustomerPortalController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    public CustomerPortalController(ICustomerPortalService portal, UserManager<ApplicationUser> users)
    {
        _context = context;
        _userManager = userManager;
        _portal = portal;
        _users = users;
    }

    private async Task<Customer?> GetCurrentCustomerAsync()
    private async Task<(Customer? customer, string userId)> GetCustomerAsync()
    {
        var userId = _userManager.GetUserId(User);

        return await _context.Customers
            .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);
        var user = await _users.GetUserAsync(User);
        if (user == null) return (null, string.Empty);
        return (await _portal.GetCustomerAsync(user.Id, user.Email), user.Id);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var customer = await GetCurrentCustomerAsync();
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return View("NotLinked");

        if (customer == null)
            return NotFound("Customer profile not found.");

        var deliveries = await _context.Deliveries
            .Where(d => d.CustomerId == customer.CustomerId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

        return View(deliveries);
        return View(await _portal.GetDashboardAsync(customer));
    }

    [HttpGet]
    public IActionResult Create()
    [HttpGet("deliveries")]
    public async Task<IActionResult> Deliveries(DeliveryStatus? status)
    {
        return View(new CustomerDeliveryRequestViewModel());
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return View("NotLinked");

        ViewData["Status"] = status;
        return View(await _portal.GetDeliveriesAsync(customer.CustomerId, status));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerDeliveryRequestViewModel model)
    [HttpGet("deliveries/{id:int}")]
    public async Task<IActionResult> Details(int id)
    {
        if (!ModelState.IsValid)
            return View(model);
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return View("NotLinked");

        var customer = await GetCurrentCustomerAsync();

        if (customer == null)
            return NotFound("Customer profile not found.");

        if (model.ScheduledDate.Date < DateTime.Today)
        {
            ModelState.AddModelError(
                nameof(model.ScheduledDate),
                "Scheduled date cannot be in the past.");
        var delivery = await _portal.GetDeliveryAsync(customer.CustomerId, id);
        if (delivery == null) return NotFound();   // someone else's delivery looks the same as a missing one

            return View(model);
        return View(delivery);
    }

        var userId = _userManager.GetUserId(User);

        var delivery = new Delivery
    [HttpGet("request")]
    public async Task<IActionResult> RequestDelivery()
    {
            CustomerId = customer.CustomerId,
            CreatedByUserId = userId!,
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
        var (customer, _) = await GetCustomerAsync();
        if (customer == null) return View("NotLinked");

        _context.DeliveryStatusHistories.Add(new DeliveryStatusHistory
        return View(new RequestDeliveryViewModel
        {
            DeliveryId = delivery.DeliveryId,
            ChangedByUserId = userId!,
            PreviousStatus = null,
            NewStatus = DeliveryStatus.Pending,
            ChangedAt = DateTime.UtcNow,
            Notes = "Delivery request submitted by customer."
            PickupAddress = customer.Address,
            ScheduledDate = DateTime.Today.AddDays(1).AddHours(9)
        });

        await _context.SaveChangesAsync();

        TempData["Success"] = "Your delivery request has been submitted.";

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Track(int id)
    [HttpPost("request")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestDelivery(RequestDeliveryViewModel model)
    {
        var customer = await GetCurrentCustomerAsync();

        if (customer == null)
            return NotFound("Customer profile not found.");

        var delivery = await _context.Deliveries
            .Include(d => d.StatusHistory)
            .FirstOrDefaultAsync(d =>
                d.DeliveryId == id &&
                d.CustomerId == customer.CustomerId);
        var (customer, userId) = await GetCustomerAsync();
        if (customer == null) return View("NotLinked");

        if (delivery == null)
            return NotFound();
        if (model.ScheduledDate.HasValue && model.ScheduledDate.Value < DateTime.Now.AddMinutes(-5))
            ModelState.AddModelError(nameof(model.ScheduledDate), "The pickup time cannot be in the past.");

        var timeline = delivery.StatusHistory
            .OrderBy(h => h.ChangedAt)
            .ToList();
        if (!ModelState.IsValid) return View(model);

        var id = await _portal.RequestDeliveryAsync(customer, model, userId);
        TempData["Success"] = "Your delivery request was sent. We will assign a driver soon.";
        return RedirectToAction(nameof(Details), new { id });
        return View(timeline);
    }
}

