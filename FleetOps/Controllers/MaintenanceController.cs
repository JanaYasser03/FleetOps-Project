using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FleetOps.Controllers;

[Authorize(Roles = "Admin,FleetManager")]
public class MaintenanceController : Controller
{
    private readonly IMaintenanceService _maintenance;
    private readonly IMaintenanceProviderService _providers;
    private readonly IVehicleService _vehicles;

    public MaintenanceController(
        IMaintenanceService maintenance,
        IMaintenanceProviderService providers,
        IVehicleService vehicles)
    {
        _maintenance = maintenance;
        _providers = providers;
        _vehicles = vehicles;
    }

    public async Task<IActionResult> Index(string? search, MaintenanceStatus? status)
    {
        ViewData["Search"] = search;
        ViewData["Status"] = status;

        return View(await _maintenance.GetAllAsync(search, status));
    }

    public async Task<IActionResult> Create()
    {
        await LoadListsAsync();
        return View(new MaintenanceRecord { ScheduledDate = FleetRules.Today });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("VehicleId,MaintenanceProviderId,MaintenanceType,Description,ScheduledDate,CompletedDate,NextMaintenanceDate,Cost,Status")] MaintenanceRecord record)
    {
        if (!ModelState.IsValid)
        {
            await LoadListsAsync();
            return View(record);
        }

        await _maintenance.CreateAsync(record);
        TempData["Success"] = "Maintenance record added successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var record = await _maintenance.GetByIdAsync(id);
        if (record == null) return NotFound();

        await LoadListsAsync();
        return View(record);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("MaintenanceId,VehicleId,MaintenanceProviderId,MaintenanceType,Description,ScheduledDate,CompletedDate,NextMaintenanceDate,Cost,Status")] MaintenanceRecord record)
    {
        if (id != record.MaintenanceId) return NotFound();

        if (!ModelState.IsValid)
        {
            await LoadListsAsync();
            return View(record);
        }

        await _maintenance.UpdateAsync(record);
        TempData["Success"] = "Maintenance record updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await _maintenance.DeleteAsync(id);
        TempData["Success"] = "Maintenance record deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadListsAsync()
    {
        var vehicles = await _vehicles.GetAllAsync(null, null);
        var providers = await _providers.GetAllAsync(null);

        ViewData["Vehicles"] = vehicles
            .Select(v => new SelectListItem($"{v.PlateNumber} - {v.Make} {v.Model}", v.VehicleId.ToString()))
            .ToList();

        ViewData["Providers"] = providers
            .Select(p => new SelectListItem(p.ProviderName, p.MaintenanceProviderId.ToString()))
            .ToList();
    }
}