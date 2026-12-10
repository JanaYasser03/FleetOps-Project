using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Deliveries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.StaffRoles)]
public class DeliveriesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IDeliveryService _deliveries;
    private readonly UserManager<ApplicationUser> _userManager;

    public DeliveriesController(
        ApplicationDbContext context,
        IDeliveryService deliveries,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _deliveries = deliveries;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? search, DeliveryStatus? status)
    {
        var deliveries = await _deliveries.GetAllAsync(search, status);

        ViewData["Search"] = search;
        ViewData["Status"] = status;

        return View(deliveries);
    }

    public async Task<IActionResult> Details(int id)
    {
        var delivery = await _deliveries.GetByIdAsync(id);

        if (delivery == null)
            return NotFound();

        ViewData["NextStatuses"] = _deliveries.GetAllowedNextStatuses(delivery.Status);

        return View(delivery);
    }

    public async Task<IActionResult> Create()
    {
        await LoadCustomersAsync();

        return View(new Delivery
        {
            ScheduledDate = DateTime.Today.AddHours(9),
            DurationHours = DeliveryService.DefaultDurationHours
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Delivery delivery)
    {
        SkipEmptyItems(delivery);

        if (!delivery.Items.Any())
            ModelState.AddModelError("Items", "Add at least one item.");

        if (!await _context.Customers.AnyAsync(c => c.CustomerId == delivery.CustomerId))
            ModelState.AddModelError(nameof(Delivery.CustomerId), "Choose a customer.");

        if (DateOnly.FromDateTime(delivery.ScheduledDate) < FleetRules.Today)
            ModelState.AddModelError(nameof(Delivery.ScheduledDate), "Choose today or a later date.");

        if (!ModelState.IsValid)
        {
            await LoadCustomersAsync(delivery.CustomerId);
            return View(delivery);
        }

        var id = await _deliveries.CreateAsync(delivery, _userManager.GetUserId(User)!);

        TempData["Success"] = "Delivery created.";

        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var delivery = await _deliveries.GetByIdAsync(id);

        if (delivery == null)
            return NotFound();

        if (delivery.Status != DeliveryStatus.Pending)
        {
            TempData["Error"] = "Only Pending deliveries can be edited.";
            return RedirectToAction(nameof(Details), new { id });
        }

        await LoadCustomersAsync(delivery.CustomerId);

        return View(delivery);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Delivery delivery)
    {
        if (id != delivery.DeliveryId)
            return NotFound();

        var existing = await _context.Deliveries
            .Include(d => d.Items)
            .FirstOrDefaultAsync(d => d.DeliveryId == id);

        if (existing == null)
            return NotFound();

        SkipEmptyItems(delivery);

        if (existing.Status != DeliveryStatus.Pending)
            ModelState.AddModelError(string.Empty, "Only Pending deliveries can be edited.");

        if (!delivery.Items.Any())
            ModelState.AddModelError("Items", "Add at least one item.");

        if (!await _context.Customers.AnyAsync(c => c.CustomerId == delivery.CustomerId))
            ModelState.AddModelError(nameof(Delivery.CustomerId), "Choose a customer.");

        if (DateOnly.FromDateTime(delivery.ScheduledDate) < FleetRules.Today)
            ModelState.AddModelError(nameof(Delivery.ScheduledDate), "Choose today or a later date.");

        if (!ModelState.IsValid)
        {
            await LoadCustomersAsync(delivery.CustomerId);
            return View(delivery);
        }

        existing.CustomerId = delivery.CustomerId;
        existing.Priority = delivery.Priority;
        existing.PickupAddress = delivery.PickupAddress.Trim();
        existing.DeliveryAddress = delivery.DeliveryAddress.Trim();
        existing.ScheduledDate = delivery.ScheduledDate;
        existing.DurationHours = delivery.DurationHours;
        existing.RequiredCapacity = delivery.RequiredCapacity;

        _context.DeliveryItems.RemoveRange(existing.Items);
        existing.Items = delivery.Items.ToList();

        await _context.SaveChangesAsync();

        TempData["Success"] = "Delivery updated.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, DeliveryStatus newStatus, string? notes)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Choose a status from the list.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var error = await _deliveries.ChangeStatusAsync(
            id, newStatus, _userManager.GetUserId(User)!, notes);

        if (error != null)
            TempData["Error"] = error;
        else
            TempData["Success"] = "Status changed.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id, string? reason)
    {
        var error = await _deliveries.CancelAsync(
            id, _userManager.GetUserId(User)!, reason ?? string.Empty);

        if (error != null)
            TempData["Error"] = error;
        else
            TempData["Success"] = "Delivery cancelled.";

        return RedirectToAction(nameof(Details), new { id });
    }

    private void SkipEmptyItems(Delivery delivery)
    {
        for (var i = 0; i < delivery.Items.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(delivery.Items.ElementAt(i).ItemName))
                ModelState.Remove("Items[" + i + "].ItemName");
        }

        delivery.Items = delivery.Items
            .Where(i => !string.IsNullOrWhiteSpace(i.ItemName))
            .ToList();
    }

    private async Task LoadCustomersAsync(int? customerId = null)
    {
        ViewData["Customers"] = new SelectList(
            await _deliveries.GetCustomersAsync(), "CustomerId", "FullName", customerId);
    }
}
