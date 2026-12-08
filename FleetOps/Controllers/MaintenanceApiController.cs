using FleetOps.Data;
using FleetOps.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/maintenance")]
[Authorize(Roles = "Admin,FleetManager")]
public class MaintenanceApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public MaintenanceApiController(ApplicationDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<List<MaintenanceRecord>>> GetAll(int? vehicleId, MaintenanceStatus? status)
    {
        var query = _db.MaintenanceRecords.AsNoTracking().AsQueryable();
        if (vehicleId != null) query = query.Where(r => r.VehicleId == vehicleId);
        if (status != null) query = query.Where(r => r.Status == status);
        return await query.OrderByDescending(r => r.ScheduledDate).ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MaintenanceRecord>> Get(int id)
    {
        var record = await _db.MaintenanceRecords.AsNoTracking()
            .FirstOrDefaultAsync(r => r.MaintenanceRecordId == id);
        if (record is null) return NotFound();
        return record;
    }

    [HttpGet("providers")]
    public async Task<ActionResult<List<MaintenanceProvider>>> GetProviders()
        => await _db.MaintenanceProviders.AsNoTracking()
            .Where(p => p.IsActive).OrderBy(p => p.Name).ToListAsync();

    [HttpPost]
    public async Task<ActionResult<MaintenanceRecord>> Create(MaintenanceRecord record)
    {
        record.MaintenanceRecordId = 0;
        record.Vehicle = null;
        record.Provider = null;
        record.CreatedAt = default; // DB fills it (SYSUTCDATETIME)

        await ValidateRefsAsync(record);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        _db.MaintenanceRecords.Add(record);
        await _db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = record.MaintenanceRecordId }, record);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, MaintenanceRecord input)
    {
        var saved = await _db.MaintenanceRecords.FindAsync(id);
        if (saved is null) return NotFound();

        await ValidateRefsAsync(input);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        saved.VehicleId = input.VehicleId;
        saved.ProviderId = input.ProviderId;
        saved.MaintenanceType = input.MaintenanceType;
        saved.Description = input.Description;
        saved.ScheduledDate = input.ScheduledDate;
        saved.CompletionDate = input.CompletionDate;
        saved.Cost = input.Cost;
        saved.Status = input.Status;

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var saved = await _db.MaintenanceRecords.FindAsync(id);
        if (saved is null) return NotFound();

        _db.MaintenanceRecords.Remove(saved);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task ValidateRefsAsync(MaintenanceRecord record)
    {
        if (!await _db.Vehicles.AnyAsync(v => v.VehicleId == record.VehicleId))
            ModelState.AddModelError(nameof(MaintenanceRecord.VehicleId), "Vehicle not found.");

        if (!await _db.MaintenanceProviders.AnyAsync(p => p.ProviderId == record.ProviderId))
            ModelState.AddModelError(nameof(MaintenanceRecord.ProviderId), "Provider not found.");
    }
}
