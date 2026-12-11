using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers;

[Authorize(Roles = "Admin,FleetManager")]
public class VehiclesController : Controller
{
    private readonly IVehicleService _vehicles;

    public VehiclesController(IVehicleService vehicles)
    {
        _vehicles = vehicles;
    }

    // GET /Vehicles
    public async Task<IActionResult> Index(string? search, VehicleStatus? status)
    {
        ViewData["Search"] = search;
        ViewData["Status"] = status;

        var vehicles = await _vehicles.GetAllAsync(search, status);
        return View(vehicles);
    }

    // GET /Vehicles/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var vehicle = await _vehicles.GetByIdAsync(id);
        if (vehicle == null) return NotFound();

        ViewBag.AssignmentHistory = await _vehicles.GetAssignmentHistoryAsync(id);

        return View(vehicle);
    }

    // GET /Vehicles/Create
    public IActionResult Create()
    {
        return View(new Vehicle { Year = (short)DateTime.Today.Year });
    }

    // POST /Vehicles/Create
    // [Bind] lists the only fields the form is allowed to set (protects against over-posting).
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("PlateNumber,Make,Model,Year,Capacity,FuelType,CurrentMileage,Status")] Vehicle vehicle)
    {
        if (await _vehicles.PlateNumberExistsAsync(vehicle.PlateNumber))
        {
            ModelState.AddModelError(nameof(Vehicle.PlateNumber), "A vehicle with this plate number already exists.");
        }

        if (!ModelState.IsValid) return View(vehicle);

        await _vehicles.CreateAsync(vehicle);
        TempData["Success"] = "Vehicle added successfully.";
        return RedirectToAction(nameof(Details), new { id = vehicle.VehicleId });
    }

    // GET /Vehicles/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var vehicle = await _vehicles.GetByIdAsync(id);
        if (vehicle == null) return NotFound();

        return View(vehicle);
    }

    // POST /Vehicles/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("VehicleId,PlateNumber,Make,Model,Year,Capacity,FuelType,CurrentMileage,Status")] Vehicle vehicle)
    {
        if (id != vehicle.VehicleId) return NotFound();

        if (await _vehicles.PlateNumberExistsAsync(vehicle.PlateNumber, vehicle.VehicleId))
        {
            ModelState.AddModelError(nameof(Vehicle.PlateNumber), "Another vehicle already uses this plate number.");
        }

        if (!ModelState.IsValid) return View(vehicle);

        await _vehicles.UpdateAsync(vehicle);
        TempData["Success"] = "Vehicle updated successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /Vehicles/Delete/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _vehicles.DeleteAsync(id);

        if (deleted)
        {
            TempData["Success"] = "Vehicle deleted.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = "This vehicle cannot be deleted because deliveries, maintenance or cost records use it. " +
                            "Set its status to \"Out of service\" instead.";
        return RedirectToAction(nameof(Details), new { id });
    }
}
