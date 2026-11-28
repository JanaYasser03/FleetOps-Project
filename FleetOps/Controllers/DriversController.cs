using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FleetOps.Controllers;

[Authorize(Roles = "Admin,FleetManager")]
public class DriversController : Controller
{
    private readonly IDriverService _drivers;

    public DriversController(IDriverService drivers)
    {
        _drivers = drivers;
    }

    // GET /Drivers
    public async Task<IActionResult> Index(string? search, EmploymentStatus? status)
    {
        ViewData["Search"] = search;
        ViewData["Status"] = status;

        var drivers = await _drivers.GetAllAsync(search, status);
        return View(drivers);
    }

    // GET /Drivers/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var driver = await _drivers.GetByIdAsync(id);
        if (driver == null) return NotFound();

        return View(driver);
    }

    // GET /Drivers/Create
    public async Task<IActionResult> Create()
    {
        await LoadUserAccountsAsync(null);
        return View(new Driver { LicenseExpiryDate = FleetRules.Today.AddYears(1) });
    }

    // POST /Drivers/Create
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("UserId,FullName,PhoneNumber,Email,LicenseNumber,LicenseExpiryDate,EmploymentStatus")] Driver driver)
    {
        await CheckUniqueFieldsAsync(driver, excludeDriverId: null);

        if (!ModelState.IsValid)
        {
            await LoadUserAccountsAsync(driver.UserId);
            return View(driver);
        }

        await _drivers.CreateAsync(driver);
        TempData["Success"] = "Driver added successfully.";
        return RedirectToAction(nameof(Details), new { id = driver.DriverId });
    }

    // GET /Drivers/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var driver = await _drivers.GetByIdAsync(id);
        if (driver == null) return NotFound();

        await LoadUserAccountsAsync(driver.UserId);
        return View(driver);
    }

    // POST /Drivers/Edit/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("DriverId,UserId,FullName,PhoneNumber,Email,LicenseNumber,LicenseExpiryDate,EmploymentStatus")] Driver driver)
    {
        if (id != driver.DriverId) return NotFound();

        await CheckUniqueFieldsAsync(driver, excludeDriverId: driver.DriverId);

        if (!ModelState.IsValid)
        {
            await LoadUserAccountsAsync(driver.UserId);
            return View(driver);
        }

        await _drivers.UpdateAsync(driver);
        TempData["Success"] = "Driver updated successfully.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /Drivers/Delete/5
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _drivers.DeleteAsync(id);

        if (deleted)
        {
            TempData["Success"] = "Driver deleted.";
            return RedirectToAction(nameof(Index));
        }

        TempData["Error"] = "This driver cannot be deleted because deliveries, fuel or expense records use them. " +
                            "Set their employment status to \"Terminated\" instead.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // ----- private helpers -----

    // Licence number and user account must be unique (rules from the ERD).
    private async Task CheckUniqueFieldsAsync(Driver driver, int? excludeDriverId)
    {
        if (await _drivers.LicenseNumberExistsAsync(driver.LicenseNumber, excludeDriverId))
        {
            ModelState.AddModelError(nameof(Driver.LicenseNumber), "Another driver already has this licence number.");
        }

        if (!string.IsNullOrEmpty(driver.UserId) &&
            await _drivers.UserAlreadyLinkedAsync(driver.UserId, excludeDriverId))
        {
            ModelState.AddModelError(nameof(Driver.UserId), "This user account is already linked to another driver.");
        }
    }

    // Fills the "User account" dropdown on the Create/Edit form.
    private async Task LoadUserAccountsAsync(string? currentUserId)
    {
        var users = await _drivers.GetUnlinkedUserAccountsAsync(currentUserId);

        ViewData["UserAccounts"] = users
            .Select(u => new SelectListItem($"{u.FullName} ({u.Email})", u.Id, u.Id == currentUserId))
            .ToList();
    }
}
