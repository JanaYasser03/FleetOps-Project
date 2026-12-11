using System.Security.Claims;
using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Mvc;
using FleetOps.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.StaffRoles)]
public class DeliveriesController : Controller
{
    private readonly ApplicationDbContext _context;

    public DeliveriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(string? search, DeliveryStatus? status, bool delayed = false)
    {
        var deliveries = _context.Deliveries
            .Include(d => d.Customer)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            deliveries = deliveries.Where(d =>
                (d.Customer != null && d.Customer.FullName.Contains(search)) ||
                d.PickupAddress.Contains(search) ||
                d.DeliveryAddress.Contains(search));
        }

        if (status.HasValue)
        {
            deliveries = deliveries.Where(d => d.Status == status.Value);
        }

        if (delayed)
        {
            // Same rule as Delivery.IsDelayed, written out so the database can filter it.
            var now = DateTime.Now;
            deliveries = deliveries.Where(d =>
                d.Status != DeliveryStatus.Delivered &&
                d.Status != DeliveryStatus.Cancelled &&
                d.Status != DeliveryStatus.Failed &&
                d.ScheduledDate < now);
        }

        ViewData["Delayed"] = delayed;

        ViewData["Search"] = search;
        ViewData["Status"] = status;

        var result = await deliveries
            .OrderByDescending(d => d.ScheduledDate)
            .ToListAsync();

        return View(result);
    }


    private async Task LoadCustomersAsync()
    {
        ViewBag.Customers = new SelectList(
            await _context.Customers
                .OrderBy(c => c.FullName)
                .ToListAsync(),
            "CustomerId",
            "FullName");
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await LoadCustomersAsync();
        return View(new StaffCreateDeliveryViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StaffCreateDeliveryViewModel model)
    {
        if (model.ScheduledDate.Date < DateTime.Today)
        {
            ModelState.AddModelError(
                nameof(model.ScheduledDate),
                "Scheduled date cannot be in the past.");
        }

        var customerExists = await _context.Customers
            .AnyAsync(c => c.CustomerId == model.CustomerId);

        if (!customerExists)
        {
            ModelState.AddModelError(
                nameof(model.CustomerId), "Please select a valid customer.");
        }

        if (!ModelState.IsValid)
        {
            await LoadCustomersAsync();
            return View(model);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var delivery = new Delivery
        {
            CustomerId = model.CustomerId,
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

        delivery.StatusHistory.Add(new DeliveryStatusHistory
        {
            Delivery = delivery,
            ChangedByUserId = userId!,
            PreviousStatus = null,
            NewStatus = DeliveryStatus.Pending,
            ChangedAt = DateTime.UtcNow,
            Notes = "Delivery created by staff."
        });

        _context.Deliveries.Add(delivery);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Delivery created successfully.";
        return RedirectToAction(nameof(Index));
    }

}