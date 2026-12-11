using FleetOps.Data;
using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace FleetOps.Controllers.Api;

/// <summary>Fuel purchase records. Shown in Swagger (Development) at /swagger.</summary>
[ApiController]
[Route("api/fuel-records")]
[Produces("application/json")]
[Authorize(Roles = "Admin,FleetManager")]
public class FuelRecordsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public FuelRecordsApiController(ApplicationDbContext db) => _db = db;

    /// <summary>List fuel records, newest first. All filters are optional.</summary>
    /// <param name="vehicleId">Only records of this vehicle.</param>
    /// <param name="driverId">Only records of this driver.</param>
    /// <param name="from">Fuel date on or after this date.</param>
    /// <param name="to">Fuel date on or before this date.</param>
    /// <param name="search">Part of the fuel station name or vehicle plate number.</param>
    [HttpGet]
    [ProducesResponseType(typeof(List<FuelRecordResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<FuelRecordResponse>>> GetAll(
        int? vehicleId, int? driverId, DateTime? from, DateTime? to, string? search)
    {
        var query = _db.FuelRecords.AsNoTracking().AsQueryable();

        if (vehicleId != null) query = query.Where(f => f.VehicleID == vehicleId);
        if (driverId != null) query = query.Where(f => f.DriverID == driverId);
        if (from != null) query = query.Where(f => f.FuelDate >= from.Value.Date);
        if (to != null) query = query.Where(f => f.FuelDate < to.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(f => f.FuelStation.Contains(text) || f.Vehicle.PlateNumber.Contains(text));
        }

        return await query
            .OrderByDescending(f => f.FuelDate).ThenByDescending(f => f.FuelRecordID)
            .Select(f => new FuelRecordResponse
            {
                FuelRecordId = f.FuelRecordID,
                VehicleId = f.VehicleID,
                VehiclePlate = f.Vehicle.PlateNumber,
                DriverId = f.DriverID,
                DriverName = f.Driver != null ? f.Driver.FullName : null,
                DeliveryId = f.DeliveryID,
                FuelDate = f.FuelDate,
                Quantity = f.Quantity,
                Cost = f.Cost,
                MileageAtRefuel = f.MileageAtRefuel,
                FuelStation = f.FuelStation
            })
            .ToListAsync();
    }

    /// <summary>Get one fuel record.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(FuelRecordResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FuelRecordResponse>> Get(int id)
    {
        var record = await _db.FuelRecords.AsNoTracking()
            .Where(f => f.FuelRecordID == id)
            .Select(f => new FuelRecordResponse
            {
                FuelRecordId = f.FuelRecordID,
                VehicleId = f.VehicleID,
                VehiclePlate = f.Vehicle.PlateNumber,
                DriverId = f.DriverID,
                DriverName = f.Driver != null ? f.Driver.FullName : null,
                DeliveryId = f.DeliveryID,
                FuelDate = f.FuelDate,
                Quantity = f.Quantity,
                Cost = f.Cost,
                MileageAtRefuel = f.MileageAtRefuel,
                FuelStation = f.FuelStation
            })
            .FirstOrDefaultAsync();

        if (record is null) return NotFound();
        return record;
    }

    /// <summary>Total litres and cost, grouped by vehicle (optionally for one date range).</summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(List<FuelSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<FuelSummaryResponse>>> Summary(DateTime? from, DateTime? to)
    {
        var query = _db.FuelRecords.AsNoTracking().AsQueryable();
        if (from != null) query = query.Where(f => f.FuelDate >= from.Value.Date);
        if (to != null) query = query.Where(f => f.FuelDate < to.Value.Date.AddDays(1));

        return await query
            .GroupBy(f => new { f.VehicleID, f.Vehicle.PlateNumber })
            .Select(g => new FuelSummaryResponse
            {
                VehicleId = g.Key.VehicleID,
                VehiclePlate = g.Key.PlateNumber,
                Refuels = g.Count(),
                TotalQuantity = g.Sum(f => f.Quantity),
                TotalCost = g.Sum(f => f.Cost)
            })
            .OrderBy(s => s.VehiclePlate)
            .ToListAsync();
    }

    /// <summary>Add a fuel record.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(FuelRecordResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<FuelRecordResponse>> Create(FuelRecordRequest input)
    {
        await ValidateRefsAsync(input);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var record = new FuelRecord();
        Apply(record, input);
        _db.FuelRecords.Add(record);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = record.FuelRecordID }, (await Get(record.FuelRecordID)).Value);
    }

    /// <summary>Replace a fuel record.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, FuelRecordRequest input)
    {
        var saved = await _db.FuelRecords.FindAsync(id);
        if (saved is null) return NotFound();

        await ValidateRefsAsync(input);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        Apply(saved, input);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Delete a fuel record.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var saved = await _db.FuelRecords.FindAsync(id);
        if (saved is null) return NotFound();

        _db.FuelRecords.Remove(saved);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static void Apply(FuelRecord record, FuelRecordRequest input)
    {
        record.VehicleID = input.VehicleId;
        record.DriverID = input.DriverId;
        record.DeliveryID = input.DeliveryId;
        record.FuelDate = input.FuelDate;
        record.Quantity = input.Quantity;
        record.Cost = input.Cost;
        record.MileageAtRefuel = input.MileageAtRefuel;
        record.FuelStation = input.FuelStation.Trim();
    }

    private async Task ValidateRefsAsync(FuelRecordRequest input)
    {
        if (!await _db.Vehicles.AnyAsync(v => v.VehicleId == input.VehicleId))
            ModelState.AddModelError(nameof(FuelRecordRequest.VehicleId), "Vehicle not found.");

        if (!await _db.Drivers.AnyAsync(d => d.DriverId == input.DriverId))
            ModelState.AddModelError(nameof(FuelRecordRequest.DriverId), "Driver not found.");

        if (!await _db.Deliveries.AnyAsync(d => d.DeliveryId == input.DeliveryId))
            ModelState.AddModelError(nameof(FuelRecordRequest.DeliveryId), "Delivery not found.");
    }
}
