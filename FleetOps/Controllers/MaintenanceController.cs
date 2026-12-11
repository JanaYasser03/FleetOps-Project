using FleetOps.Data;
using FleetOps.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

[Authorize(Roles = "Admin,FleetManager")]
public class MaintenanceController : Controller
{
    private readonly ApplicationDbContext _db;

    public MaintenanceController(ApplicationDbContext db)
    {
        _db = db;
    }

    // GET: /Maintenance
    public async Task<IActionResult> Index(
        string? search,
        int? vehicleId,
        MaintenanceStatus? status)
    {
        ViewData["Search"] = search;
        ViewData["VehicleId"] = vehicleId;
        ViewData["Status"] = status;

        await LoadDropdownsAsync(vehicleId);

        var query = _db.MaintenanceRecords
            .AsNoTracking()
            .Include(r => r.Vehicle)
            .Include(r => r.Provider)
            .AsQueryable();

        if (vehicleId.HasValue)
        {
            query = query.Where(r => r.VehicleId == vehicleId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(r =>
                (r.Description != null && r.Description.Contains(text)) ||
                r.Vehicle!.PlateNumber.Contains(text) ||
                r.Provider!.Name.Contains(text));
        }

        if (status.HasValue)
        {
            query = query.Where(r => r.Status == status.Value);
        }

        var records = await query
            .OrderByDescending(r => r.ScheduledDate)
            .ToListAsync();

        return View(records);
    }

    // GET: /Maintenance/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var record = await _db.MaintenanceRecords
            .AsNoTracking()
            .Include(r => r.Vehicle)
            .Include(r => r.Provider)
            .FirstOrDefaultAsync(r => r.MaintenanceRecordId == id);

        if (record == null)
        {
            return NotFound();
        }

        return View(record);
    }

    // GET: /Maintenance/Create
    public async Task<IActionResult> Create()
    {
        await LoadDropdownsAsync();

        return View(new MaintenanceRecord
        {
            ScheduledDate = DateOnly.FromDateTime(DateTime.Today),
            Status = MaintenanceStatus.Scheduled
        });
    }

    // POST: /Maintenance/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("VehicleId,ProviderId,MaintenanceType,Description,ScheduledDate,CompletionDate,Cost,Status")]
        MaintenanceRecord record)
    {
        await ValidateRefsAsync(record);

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(
                record.VehicleId,
                record.ProviderId);

            return View(record);
        }

        record.CreatedAt = DateTime.UtcNow;

        _db.MaintenanceRecords.Add(record);
        await _db.SaveChangesAsync();

        await SyncVehicleStatusAsync(record.VehicleId);

        TempData["Success"] = "Maintenance record added successfully.";

        return RedirectToAction(
            nameof(Details),
            new { id = record.MaintenanceRecordId });
    }

    // GET: /Maintenance/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var record = await _db.MaintenanceRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.MaintenanceRecordId == id);

        if (record == null)
        {
            return NotFound();
        }

        await LoadDropdownsAsync(
            record.VehicleId,
            record.ProviderId);

        return View(record);
    }

    // POST: /Maintenance/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("MaintenanceRecordId,VehicleId,ProviderId,MaintenanceType,Description,ScheduledDate,CompletionDate,Cost,Status")]
        MaintenanceRecord record)
    {
        if (id != record.MaintenanceRecordId)
        {
            return NotFound();
        }

        var saved = await _db.MaintenanceRecords
            .FirstOrDefaultAsync(r => r.MaintenanceRecordId == id);

        if (saved == null)
        {
            return NotFound();
        }

        await ValidateRefsAsync(record);

        if (!ModelState.IsValid)
        {
            await LoadDropdownsAsync(
                record.VehicleId,
                record.ProviderId);

            return View(record);
        }

        saved.VehicleId = record.VehicleId;
        saved.ProviderId = record.ProviderId;
        saved.MaintenanceType = record.MaintenanceType;
        saved.Description = record.Description;
        saved.ScheduledDate = record.ScheduledDate;
        saved.CompletionDate = record.CompletionDate;
        saved.Cost = record.Cost;
        saved.Status = record.Status;

        await _db.SaveChangesAsync();

        await SyncVehicleStatusAsync(saved.VehicleId);

        TempData["Success"] = "Maintenance record updated successfully.";

        return RedirectToAction(
            nameof(Details),
            new { id = saved.MaintenanceRecordId });
    }

    // POST: /Maintenance/Complete/5
    // Finishes the job and puts the vehicle back on the road (Available) unless it is Out of service.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Complete(int id)
    {
        var record = await _db.MaintenanceRecords
            .FirstOrDefaultAsync(r => r.MaintenanceRecordId == id);

        if (record == null)
        {
            return NotFound();
        }

        if (record.Status == MaintenanceStatus.Completed)
        {
            TempData["Error"] = "This maintenance record is already completed.";
            return RedirectToAction(nameof(Details), new { id });
        }

        record.Status = MaintenanceStatus.Completed;
        record.CompletionDate ??= FleetRules.Today;

        await _db.SaveChangesAsync();
        await SyncVehicleStatusAsync(record.VehicleId);

        TempData["Success"] = "Maintenance marked complete. The vehicle is available again unless it is out of service.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST: /Maintenance/Delete/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var record = await _db.MaintenanceRecords
            .FirstOrDefaultAsync(r => r.MaintenanceRecordId == id);

        if (record == null)
        {
            return NotFound();
        }

        _db.MaintenanceRecords.Remove(record);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Maintenance record deleted successfully.";

        return RedirectToAction(nameof(Index));
    }

    // Private helpers

    /// <summary>
    /// Keeps the vehicle status in step with maintenance work: a vehicle with a job in progress is
    /// Under maintenance (so it cannot be assigned), and it goes back to Available once no job is in
    /// progress. A vehicle marked Out of service is left alone.
    /// </summary>
    private async Task SyncVehicleStatusAsync(int vehicleId)
    {
        var vehicle = await _db.Vehicles
            .FirstOrDefaultAsync(v => v.VehicleId == vehicleId);

        if (vehicle == null || vehicle.Status == VehicleStatus.OutOfService)
        {
            return;
        }

        var inWorkshop = await _db.MaintenanceRecords
            .AnyAsync(r => r.VehicleId == vehicleId && r.Status == MaintenanceStatus.InProgress);

        if (inWorkshop && vehicle.Status == VehicleStatus.Available)
        {
            vehicle.Status = VehicleStatus.UnderMaintenance;
        }
        else if (!inWorkshop && vehicle.Status == VehicleStatus.UnderMaintenance)
        {
            vehicle.Status = VehicleStatus.Available;
        }

        await _db.SaveChangesAsync();
    }

    private async Task ValidateRefsAsync(MaintenanceRecord record)
    {
        var vehicleExists = await _db.Vehicles
            .AnyAsync(v => v.VehicleId == record.VehicleId);

        if (!vehicleExists)
        {
            ModelState.Remove(nameof(MaintenanceRecord.VehicleId));
            ModelState.AddModelError(
                nameof(MaintenanceRecord.VehicleId),
                "Please select a valid vehicle.");
        }

        var providerExists = await _db.MaintenanceProviders
            .AnyAsync(p => p.ProviderId == record.ProviderId && p.IsActive);

        if (!providerExists)
        {
            ModelState.Remove(nameof(MaintenanceRecord.ProviderId));
            ModelState.AddModelError(
                nameof(MaintenanceRecord.ProviderId),
                "Please select an active maintenance provider.");
        }
    }

    private async Task LoadDropdownsAsync(
        int? selectedVehicleId = null,
        int? selectedProviderId = null)
    {
        var vehicles = await _db.Vehicles
            .AsNoTracking()
            .OrderBy(v => v.PlateNumber)
            .ToListAsync();

        var providers = await _db.MaintenanceProviders
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Name)
            .ToListAsync();

        ViewData["Vehicles"] = vehicles.Select(v => new SelectListItem
        {
            Text = $"{v.PlateNumber} - {v.Make} {v.Model} ({v.Year})",
            Value = v.VehicleId.ToString(),
            Selected = v.VehicleId == selectedVehicleId
        }).ToList();

        ViewData["Providers"] = providers.Select(p => new SelectListItem
        {
            Text = p.Name,
            Value = p.ProviderId.ToString(),
            Selected = p.ProviderId == selectedProviderId
        }).ToList();
    }
}