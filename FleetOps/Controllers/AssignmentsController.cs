using System.Security.Claims;
using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.StaffRoles)]
public class AssignmentsController : Controller
{
    private readonly ApplicationDbContext _context;

    public AssignmentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index(AssignmentStatus? status)
    {
        var assignments = _context.DeliveryAssignments
            .Include(a => a.Delivery)
            .Include(a => a.Vehicle)
            .Include(a => a.Driver)
            .AsQueryable();

        if (status.HasValue)
            assignments = assignments.Where(a => a.Status == status.Value);

        ViewData["Status"] = status;

        var result = await assignments
            .OrderByDescending(a => a.AssignedAt)
            .ToListAsync();

        return View(result);
    }

    [HttpGet]
    public async Task<IActionResult> Assign(int deliveryId)
    {
        var delivery = await _context.Deliveries
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
            return NotFound();

        var hasActiveAssignment = await _context.DeliveryAssignments
            .AnyAsync(a => a.DeliveryId == deliveryId &&
                (a.Status == AssignmentStatus.Assigned ||
                 a.Status == AssignmentStatus.InProgress));

        if (hasActiveAssignment)
        {
            TempData["Error"] = "This delivery already has an active assignment.";
            return RedirectToAction("Details", "Deliveries",
                new { id = deliveryId });
        }

        await LoadAvailableResourcesAsync(delivery);

        return View(delivery);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(
        int deliveryId, int vehicleId, int driverId)
    {
        var delivery = await _context.Deliveries
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null)
            return NotFound();

        var vehicle = await _context.Vehicles
            .FirstOrDefaultAsync(v => v.VehicleId == vehicleId);

        var driver = await _context.Drivers
            .FirstOrDefaultAsync(d => d.DriverId == driverId);

        if (vehicle == null || !vehicle.IsAssignable)
            ModelState.AddModelError("", "The selected vehicle is not available.");

        if (vehicle != null && vehicle.Capacity < delivery.RequiredCapacity)
            ModelState.AddModelError("", "The selected vehicle does not have enough capacity.");

        if (driver == null ||
            driver.EmploymentStatus != EmploymentStatus.Active ||
            driver.IsLicenseExpired)
        {
            ModelState.AddModelError("", "The selected driver is not eligible for assignment.");
        }

        var hasActiveAssignment = await _context.DeliveryAssignments
            .AnyAsync(a => a.DeliveryId == deliveryId &&
                (a.Status == AssignmentStatus.Assigned ||
                 a.Status == AssignmentStatus.InProgress));

        if (hasActiveAssignment)
            ModelState.AddModelError("", "This delivery already has an active assignment.");

        if (!ModelState.IsValid)
        {
            await LoadAvailableResourcesAsync(delivery);
            return View(delivery);
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var assignment = new DeliveryAssignment
        {
            DeliveryId = deliveryId,
            VehicleId = vehicleId,
            DriverId = driverId,
            AssignedByUserId = userId!,
            AssignedAt = DateTime.UtcNow,
            Status = AssignmentStatus.Assigned
        };

        _context.DeliveryAssignments.Add(assignment);

        await _context.SaveChangesAsync();

        TempData["Success"] = "Delivery assigned successfully.";

        return RedirectToAction("Details", "Deliveries",
            new { id = deliveryId });
    }

    private async Task LoadAvailableResourcesAsync(Delivery delivery)
    {
        var endTime = delivery.ScheduledDate.AddHours((double)delivery.DurationHours);

        var unavailableVehicleIds = await _context.DeliveryAssignments
            .Where(a =>
                a.Status == AssignmentStatus.Assigned ||
                a.Status == AssignmentStatus.InProgress)
            .Where(a =>
                a.Delivery!.ScheduledDate < endTime &&
                a.Delivery.ScheduledDate.AddHours((double)a.Delivery.DurationHours)
                    > delivery.ScheduledDate)
            .Select(a => a.VehicleId)
            .ToListAsync();

        var unavailableDriverIds = await _context.DeliveryAssignments
            .Where(a =>
                a.Status == AssignmentStatus.Assigned ||
                a.Status == AssignmentStatus.InProgress)
            .Where(a =>
                a.Delivery!.ScheduledDate < endTime &&
                a.Delivery.ScheduledDate.AddHours((double)a.Delivery.DurationHours)
                    > delivery.ScheduledDate)
            .Select(a => a.DriverId)
            .ToListAsync();

        var vehicles = await _context.Vehicles
            .Where(v =>
                v.Status == VehicleStatus.Available &&
                v.Capacity >= delivery.RequiredCapacity &&
                !unavailableVehicleIds.Contains(v.VehicleId))
            .ToListAsync();

        var drivers = await _context.Drivers
            .Where(d =>
                d.EmploymentStatus == EmploymentStatus.Active &&
                d.LicenseExpiryDate >= FleetRules.Today &&
                !unavailableDriverIds.Contains(d.DriverId))
            .ToListAsync();

        vehicles = vehicles
            .Where(v => v.IsAssignable)
            .ToList();

        ViewData["Vehicles"] = new SelectList(
            vehicles.Select(v => new
            {
                v.VehicleId,
                Name = v.PlateNumber + " - " + v.Make + " " + v.Model
            }),
            "VehicleId",
            "Name"
        );

        ViewData["Drivers"] = new SelectList(
            drivers,
            "DriverId",
            "FullName"
        );
    }
}
