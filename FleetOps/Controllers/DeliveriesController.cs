using System.Security.Claims;
using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Mvc;
using FleetOps.Models.ViewModels;
using FleetOps.Services.Deliveries;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.StaffRoles)]
public class DeliveriesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IDeliveryService _deliveries;
    private readonly IDeliveryPricing _pricing;
    private readonly UserManager<ApplicationUser> _userManager;

    public DeliveriesController(
        ApplicationDbContext context,
        IDeliveryService deliveries,
        IDeliveryPricing pricing,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _deliveries = deliveries;
        _pricing = pricing;
        _userManager = userManager;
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

    public async Task<IActionResult> Details(int id)
    {
        var delivery = await _deliveries.GetByIdAsync(id);

        if (delivery == null)
        {
            return NotFound();
        }

        ViewData["NextStatuses"] = _deliveries.GetAllowedNextStatuses(delivery.Status);

        return View(delivery);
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
        ViewData["Governorates"] = _pricing.Governorates;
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
            ViewData["Governorates"] = _pricing.Governorates;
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
            Governorate = model.Governorate.Trim(),
            Status = DeliveryStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        // Priced here as well as in DeliveryService.CreateAsync, so a delivery made by staff
        // still has a price for the customer to pay.
        delivery.TotalPrice = _pricing.PriceFor(delivery);

        // Same default route as every other creation path.
        delivery.Route = DeliveryRouteFactory.CreateFor(delivery);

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


    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var delivery = await _context.Deliveries
            .Include(d => d.Customer)
            .Include(d => d.Items)
            .FirstOrDefaultAsync(d => d.DeliveryId == id);

        if (delivery == null)
            return NotFound();

        if (delivery.Status != DeliveryStatus.Pending)
        {
            TempData["Error"] = "Only Pending deliveries can be edited.";
            return RedirectToAction(nameof(Index));
        }

        ViewData["Customers"] = new SelectList(
            await _context.Customers
                .OrderBy(c => c.FullName)
                .ToListAsync(),
            "CustomerId",
            "FullName"
        );
        ViewData["Governorates"] = _pricing.Governorates;

        return View(delivery);
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Delivery model)
    {
        if (id != model.DeliveryId)
            return BadRequest();

        var delivery = await _context.Deliveries
            .Include(d => d.Items)
            .FirstOrDefaultAsync(d => d.DeliveryId == id);

        if (delivery == null)
            return NotFound();

        if (delivery.Status != DeliveryStatus.Pending)
        {
            TempData["Error"] = "Only Pending deliveries can be edited.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Ignore empty item rows from the form.
        var submittedItems = model.Items?
            .Where(i => !string.IsNullOrWhiteSpace(i.ItemName))
            .ToList() ?? new List<DeliveryItem>();

        if (model.Items != null)
        {
            var itemsList = model.Items.ToList();

            for (int i = 0; i < itemsList.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(itemsList[i].ItemName))
                {
                    foreach (var property in new[]
                    {
                    "ItemName", "Quantity", "UnitWeight",
                    "Length", "Width", "Height"
                })
                    {
                        ModelState.Remove($"Items[{i}].{property}");
                    }
                }
            }
        }

        if (!submittedItems.Any())
        {
            ModelState.AddModelError("Items",
                "At least one delivery item is required.");
        }

        var customerExists = await _context.Customers
            .AnyAsync(c => c.CustomerId == model.CustomerId);

        if (!customerExists)
        {
            ModelState.AddModelError(
                nameof(model.CustomerId),
                "Please select a valid customer.");
        }

        if (!ModelState.IsValid)
        {
            ViewData["Customers"] = new SelectList(
                await _context.Customers.OrderBy(c => c.FullName).ToListAsync(),
                "CustomerId",
                "FullName",
                model.CustomerId
            );
            ViewData["Governorates"] = _pricing.Governorates;

            return View(model);
        }

        // Update editable delivery fields.
        delivery.CustomerId = model.CustomerId;
        delivery.PickupAddress = model.PickupAddress;
        delivery.DeliveryAddress = model.DeliveryAddress;
        delivery.ScheduledDate = model.ScheduledDate;
        delivery.DurationHours = model.DurationHours;
        delivery.RequiredCapacity = model.RequiredCapacity;
        delivery.Priority = model.Priority;
        delivery.Governorate = string.IsNullOrWhiteSpace(model.Governorate)
            ? delivery.Governorate
            : model.Governorate.Trim();

        // The price follows the governorate, but only until the customer has paid:
        // changing the price after payment would not match what they were charged.
        if (!await _deliveries.IsPaidAsync(id))
            delivery.TotalPrice = _pricing.PriceFor(delivery);

        // Replace the existing items with the submitted items.
        _context.RemoveRange(delivery.Items);
        delivery.Items.Clear();

        foreach (var item in submittedItems)
        {
            delivery.Items.Add(new DeliveryItem
            {
                ItemName = item.ItemName.Trim(),
                Quantity = item.Quantity,
                UnitWeight = item.UnitWeight,
                Length = item.Length,
                Width = item.Width,
                Height = item.Height
            });
        }

        await _context.SaveChangesAsync();

        TempData["Success"] = "Delivery updated successfully.";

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
    public async Task<IActionResult> Cancel(int id, string reason)
    {
        var delivery = await _context.Deliveries
            .FirstOrDefaultAsync(d => d.DeliveryId == id);

        if (delivery == null)
        {
            return NotFound();
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["Error"] = "A cancellation reason is required.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (delivery.Status == DeliveryStatus.Cancelled ||
            delivery.Status == DeliveryStatus.Delivered)
        {
            TempData["Error"] =
                "This delivery cannot be cancelled.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Cancelling goes through the status machine, so the active assignment is cancelled
        // and the route is cancelled with it, instead of writing the status straight to the row.
        var error = await _deliveries.CancelAsync(
            id,
            _userManager.GetUserId(User)!,
            reason.Trim());

        if (error != null)
        {
            TempData["Error"] = error;
        }
        else
        {
            TempData["Success"] = "Delivery cancelled successfully.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }

}
