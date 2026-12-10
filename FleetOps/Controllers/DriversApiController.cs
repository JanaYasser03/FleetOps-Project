using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/drivers")]
[Authorize(Roles = "Admin,FleetManager")]
public class DriversApiController : ControllerBase
{
    private readonly IDriverService _drivers;
    public DriversApiController(IDriverService drivers) => _drivers = drivers;

    [HttpGet]
    public async Task<ActionResult<List<Driver>>> GetAll(string? search, EmploymentStatus? status)
        => await _drivers.GetAllAsync(search, status);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Driver>> Get(int id)
    {
        var driver = await _drivers.GetByIdAsync(id);
        if (driver is null) return NotFound();
        return driver;
    }

    [HttpPost]
    public async Task<ActionResult<Driver>> Create(Driver driver)
    {
        driver.DriverId = 0;
        driver.ApplicationUser = null;
        driver.Shifts.Clear();

        await ValidateAsync(driver, excludeDriverId: null);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        await _drivers.CreateAsync(driver);
        return CreatedAtAction(nameof(Get), new { id = driver.DriverId }, driver);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Driver driver)
    {
        if (await _drivers.GetByIdAsync(id) is null) return NotFound();
        driver.DriverId = id;
        driver.ApplicationUser = null;
        driver.Shifts.Clear();

        await ValidateAsync(driver, excludeDriverId: id);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        await _drivers.UpdateAsync(driver);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (await _drivers.GetByIdAsync(id) is null) return NotFound();
        if (!await _drivers.DeleteAsync(id))
            return Conflict(new { message = "Driver is used by deliveries, fuel or expense records. Set EmploymentStatus to Terminated instead." });
        return NoContent();
    }

    private async Task ValidateAsync(Driver driver, int? excludeDriverId)
    {
        if (await _drivers.LicenseNumberExistsAsync(driver.LicenseNumber, excludeDriverId))
            ModelState.AddModelError(nameof(Driver.LicenseNumber), "Another driver already has this licence number.");

        if (!string.IsNullOrEmpty(driver.ApplicationUserId))
        {
            if (await _drivers.UserAlreadyLinkedAsync(driver.ApplicationUserId, excludeDriverId))
                ModelState.AddModelError(nameof(Driver.ApplicationUserId), "This user account is already linked to another driver.");
            else if (!(await _drivers.GetUnlinkedUserAccountsAsync(driver.ApplicationUserId)).Any(u => u.Id == driver.ApplicationUserId))
                ModelState.AddModelError(nameof(Driver.ApplicationUserId), "User account not found.");
        }
    }
}
