using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/maintenance")]
[Authorize(Roles = "Admin,FleetManager")]
public class MaintenanceApiController : ControllerBase
{
    private readonly IMaintenanceService _maintenance;
    public MaintenanceApiController(IMaintenanceService maintenance) => _maintenance = maintenance;

    [HttpGet]
    public async Task<ActionResult<List<MaintenanceRecord>>> GetAll(int? vehicleId, MaintenanceStatus? status)
        => await _maintenance.GetFilteredAsync(vehicleId, status);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MaintenanceRecord>> Get(int id)
    {
        var record = await _maintenance.GetByIdAsync(id);
        if (record is null) return NotFound();
        return record;
    }

    [HttpGet("providers")]
    public async Task<ActionResult<List<MaintenanceProvider>>> GetProviders()
        => await _maintenance.GetActiveProvidersAsync();

    [HttpPost]
    public async Task<ActionResult<MaintenanceRecord>> Create(MaintenanceRecord record)
    {
        record.MaintenanceRecordId = 0;
        record.Vehicle = null;
        record.Provider = null;
        record.CreatedAt = default; // DB fills it (SYSUTCDATETIME)

        await ValidateRefsAsync(record);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        await _maintenance.CreateAsync(record);
        return CreatedAtAction(nameof(Get), new { id = record.MaintenanceRecordId }, record);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, MaintenanceRecord input)
    {
        if (await _maintenance.GetByIdAsync(id) is null) return NotFound();

        await ValidateRefsAsync(input);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        await _maintenance.UpdateIfExistsAsync(id, input);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _maintenance.DeleteIfExistsAsync(id)) return NotFound();
        return NoContent();
    }

    private async Task ValidateRefsAsync(MaintenanceRecord record)
    {
        var (vehicleExists, providerExists) =
            await _maintenance.ValidateReferencesAsync(record.VehicleId, record.ProviderId);

        if (!vehicleExists)
            ModelState.AddModelError(nameof(MaintenanceRecord.VehicleId), "Vehicle not found.");

        if (!providerExists)
            ModelState.AddModelError(nameof(MaintenanceRecord.ProviderId), "Provider not found.");
    }
}
