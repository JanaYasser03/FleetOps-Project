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
public class AssignmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IDeliveryService _deliveries;
    private readonly UserManager<ApplicationUser> _userManager;

    public AssignmentsController(
        ApplicationDbContext context,
        IDeliveryService deliveries,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _deliveries = deliveries;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(AssignmentStatus? status)
    {
        var assignments = _context.DeliveryAssignments
            .Include(a => a.Delivery)
            .Include(a => a.Vehicle)
            .Include(a => a.Driver)
            .AsQueryable();

        if (status.HasValue)
        {
            assignments = assignments.Where(a => a.Status == status.Value);
        }

        ViewData["Status"] = status;

        var result = await assignments
            .OrderByDescending(a => a.AssignedAt)
            .ToListAsync();

        return View(result);
    }

    public async Task<IActionResult> Assign(int deliveryId)
    {
        var delivery = await _context.Deliveries
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
            return NotFound();

        if (!await _deliveries.IsPaidAsync(deliveryId))
        {
            TempData["Error"] = DeliveryService.UnpaidMessage;
            return RedirectToAction("Details", "Deliveries", new { id = deliveryId });
        }

        await LoadOptionsAsync(delivery);

        return View(delivery);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(int deliveryId, int vehicleId, int driverId)
    {
        var delivery = await _context.Deliveries
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
            return NotFound();

        var error = await _deliveries.AssignAsync(
            deliveryId, vehicleId, driverId, _userManager.GetUserId(User)!);

        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);
            await LoadOptionsAsync(delivery);
            return View(delivery);
        }

        TempData["Success"] = "Vehicle and driver assigned.";

        return RedirectToAction("Details", "Deliveries", new { id = deliveryId });
    }

    public async Task<IActionResult> Reassign(int deliveryId)
    {
        var delivery = await _context.Deliveries
            .Include(d => d.Assignments)
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
            return NotFound();

        var active = delivery.Assignments
            .FirstOrDefault(a => a.Status == AssignmentStatus.Assigned
                              || a.Status == AssignmentStatus.InProgress);

        if (active == null || (delivery.Status != DeliveryStatus.Assigned
                            && delivery.Status != DeliveryStatus.InTransit))
        {
            TempData["Error"] = "Only an assigned or in-transit delivery can be reassigned. Use Assign instead.";

            return RedirectToAction("Details", "Deliveries", new { id = deliveryId });
        }

        ViewData["Vehicles"] = new SelectList(
            await _deliveries.GetAvailableVehiclesAsync(delivery.DeliveryId),
            "VehicleId", "PlateNumber", active.VehicleId);

        ViewData["Drivers"] = new SelectList(
            await _deliveries.GetAvailableDriversAsync(delivery.DeliveryId),
            "DriverId", "FullName", active.DriverId);

        return View(delivery);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reassign(int deliveryId, int vehicleId, int driverId, string? reason)
    {
        var delivery = await _context.Deliveries
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
            return NotFound();

        var error = await _deliveries.ReassignAsync(
            deliveryId, vehicleId, driverId, _userManager.GetUserId(User)!, reason);

        if (error != null)
        {
            ModelState.AddModelError(string.Empty, error);

            var active = await _context.DeliveryAssignments
                .FirstOrDefaultAsync(a => a.DeliveryId == deliveryId
                    && (a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress));

            ViewData["Vehicles"] = new SelectList(
                await _deliveries.GetAvailableVehiclesAsync(deliveryId),
                "VehicleId", "PlateNumber", active?.VehicleId ?? vehicleId);

            ViewData["Drivers"] = new SelectList(
                await _deliveries.GetAvailableDriversAsync(deliveryId),
                "DriverId", "FullName", active?.DriverId ?? driverId);

            return View(delivery);
        }

        TempData["Success"] = "Vehicle and driver changed.";

        return RedirectToAction("Details", "Deliveries", new { id = deliveryId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unassign(int deliveryId, string? reason)
    {
        var delivery = await _context.Deliveries
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
            return NotFound();

        var error = await _deliveries.ChangeStatusAsync(
            deliveryId,
            DeliveryStatus.Pending,
            _userManager.GetUserId(User)!,
            string.IsNullOrWhiteSpace(reason) ? "Unassigned" : reason.Trim());

        if (error != null)
            TempData["Error"] = error;
        else
            TempData["Success"] = "Assignment removed.";

        return RedirectToAction("Details", "Deliveries", new { id = deliveryId });
    }

    private async Task LoadOptionsAsync(Delivery delivery)
    {
        ViewData["Vehicles"] = new SelectList(
            await _deliveries.GetAvailableVehiclesAsync(delivery.DeliveryId), "VehicleId", "PlateNumber");

        ViewData["Drivers"] = new SelectList(
            await _deliveries.GetAvailableDriversAsync(delivery.DeliveryId), "DriverId", "FullName");
    }
}
