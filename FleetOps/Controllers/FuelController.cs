using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FleetOps.Controllers;

[Authorize(Roles = "Admin,FleetManager")]
public class FuelController : Controller
{
    private readonly IFuelService _fuel;
    private readonly IVehicleService _vehicles;
    private readonly IDriverService _drivers;

    public FuelController(IFuelService fuel, IVehicleService vehicles, IDriverService drivers)
    {
        _fuel = fuel;
        _vehicles = vehicles;
        _drivers = drivers;
    }

    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Search"] = search;
        return View(await _fuel.GetAllAsync(search));
    }

    public async Task<IActionResult> Create()
    {
        await LoadListsAsync();
        return View(new FuelRecord { FuelDate = FleetRules.Today });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("VehicleId,DriverId,DeliveryId,FuelDate,Quantity,Cost,MileageAtRefuel,FuelStation")] FuelRecord record)
    {
        if (!ModelState.IsValid)
        {
            await LoadListsAsync();
            return View(record);
        }

        await _fuel.CreateAsync(record);
        TempData["Success"] = "Fuel record added successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var record = await _fuel.GetByIdAsync(id);
        if (record == null) return NotFound();

        await LoadListsAsync();
        return View(record);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("FuelRecordId,VehicleId,DriverId,DeliveryId,FuelDate,Quantity,Cost,MileageAtRefuel,FuelStation")] FuelRecord record)
    {
        if (id != record.FuelRecordId) return NotFound();

        if (!ModelState.IsValid)
        {
            await LoadListsAsync();
            return View(record);
        }

        await _fuel.UpdateAsync(record);
        TempData["Success"] = "Fuel record updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await _fuel.DeleteAsync(id);
        TempData["Success"] = "Fuel record deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadListsAsync()
    {
        var vehicles = await _vehicles.GetAllAsync(null, null);
        var drivers = await _drivers.GetAllAsync(null, null);

        ViewData["Vehicles"] = vehicles
            .Select(v => new SelectListItem($"{v.PlateNumber} - {v.Make} {v.Model}", v.VehicleId.ToString()))
            .ToList();

        ViewData["Drivers"] = drivers
            .Select(d => new SelectListItem(d.FullName, d.DriverId.ToString()))
            .ToList();
    }
}