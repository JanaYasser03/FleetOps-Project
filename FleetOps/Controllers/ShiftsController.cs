using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FleetOps.Controllers;

[Authorize(Roles = "Admin,FleetManager")]
public class ShiftsController : Controller
{
    private readonly IDriverShiftService _shifts;
    private readonly IDriverService _drivers;

    public ShiftsController(IDriverShiftService shifts, IDriverService drivers)
    {
        _shifts = shifts;
        _drivers = drivers;
    }

    // GET /Shifts
    public async Task<IActionResult> Index(int? driverId, ShiftStatus? status)
    {
        ViewData["DriverId"] = driverId;
        ViewData["Status"] = status;
        await LoadDriversAsync(driverId);

        var shifts = await _shifts.GetAllAsync(driverId, status);
        return View(shifts);
    }

    // GET /Shifts/Create?driverId=5
    public async Task<IActionResult> Create(int? driverId)
    {
        await LoadDriversAsync(driverId);

        // Start with today's 08:00 - 16:00 so the manager only adjusts what is different.
        var today = DateTime.Today;
        return View(new DriverShift
        {
            DriverId = driverId ?? 0,
            StartTime = today.AddHours(8),
            EndTime = today.AddHours(16)
        });
    }

    // POST /Shifts/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("DriverId,StartTime,EndTime,Status")] DriverShift shift)
    {
        await CheckOverlapAsync(shift, excludeShiftId: null);

        if (!ModelState.IsValid)
        {
            await LoadDriversAsync(shift.DriverId);
            return View(shift);
        }

        await _shifts.CreateAsync(shift);
        TempData["Success"] = "Shift scheduled successfully.";
        return RedirectToAction(nameof(Index));
    }

    // GET /Shifts/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var shift = await _shifts.GetByIdAsync(id);
        if (shift == null) return NotFound();

        await LoadDriversAsync(shift.DriverId);
        return View(shift);
    }

    // POST /Shifts/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("ShiftId,DriverId,StartTime,EndTime,Status")] DriverShift shift)
    {
        if (id != shift.ShiftId) return NotFound();

        await CheckOverlapAsync(shift, excludeShiftId: shift.ShiftId);

        if (!ModelState.IsValid)
        {
            await LoadDriversAsync(shift.DriverId);
            return View(shift);
        }

        await _shifts.UpdateAsync(shift);
        TempData["Success"] = "Shift updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Shifts/Delete/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await _shifts.DeleteAsync(id);
        TempData["Success"] = "Shift deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ----- private helpers -----

    // A driver cannot work two shifts at the same time.
    // Skipped for cancelled shifts and when the time range itself is invalid (that error is already shown).
    private async Task CheckOverlapAsync(DriverShift shift, int? excludeShiftId)
    {
        if (shift.Status == ShiftStatus.Cancelled || shift.EndTime <= shift.StartTime) return;

        if (await _shifts.HasOverlapAsync(shift.DriverId, shift.StartTime, shift.EndTime, excludeShiftId))
        {
            ModelState.AddModelError(nameof(DriverShift.StartTime),
                "This driver already has a shift that overlaps this time range.");
        }
    }

    // Fills the "Driver" dropdown. Terminated drivers are hidden unless they are already on the shift.
    private async Task LoadDriversAsync(int? selectedDriverId)
    {
        var drivers = await _drivers.GetAllAsync(null, null);

        ViewData["Drivers"] = drivers
            .Where(d => d.EmploymentStatus != EmploymentStatus.Terminated || d.DriverId == selectedDriverId)
            .Select(d => new SelectListItem(d.FullName, d.DriverId.ToString(), d.DriverId == selectedDriverId))
            .ToList();
    }
}
