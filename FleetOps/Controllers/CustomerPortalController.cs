using FleetOps.Constants;
using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.Customer)]
public class CustomerPortalController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public CustomerPortalController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    private async Task<Customer?> GetCurrentCustomerAsync()
    {
        var userId = _userManager.GetUserId(User);

        return await _context.Customers
            .FirstOrDefaultAsync(c => c.ApplicationUserId == userId);
    }

    public async Task<IActionResult> Index()
    {
        var customer = await GetCurrentCustomerAsync();

        if (customer == null)
            return NotFound("Customer profile not found.");

        var deliveries = await _context.Deliveries
            .Where(d => d.CustomerId == customer.CustomerId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

        return View(deliveries);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CustomerDeliveryRequestViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerDeliveryRequestViewModel model)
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

        var delivery = new Delivery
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

        _context.DeliveryStatusHistories.Add(new DeliveryStatusHistory
        {
            DeliveryId = delivery.DeliveryId,
            ChangedByUserId = userId!,
            PreviousStatus = null,
            NewStatus = DeliveryStatus.Pending,
            ChangedAt = DateTime.UtcNow,
            Notes = "Delivery request submitted by customer."
        });

        await _context.SaveChangesAsync();

        TempData["Success"] = "Your delivery request has been submitted.";

        return RedirectToAction(nameof(Index));
    }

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
}

