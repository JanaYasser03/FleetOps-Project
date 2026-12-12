using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

/// <summary>Fuel purchase records. Shown in Swagger (Development) at /swagger.</summary>
[ApiController]
[Route("api/fuel-records")]
[Produces("application/json")]
[Authorize(Roles = "Admin,FleetManager")]
public class FuelRecordsApiController : ControllerBase
{
    private readonly IFuelService _fuel;
    public FuelRecordsApiController(IFuelService fuel) => _fuel = fuel;

    /// <summary>List fuel records, newest first. All filters are optional.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<FuelRecordResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<FuelRecordResponse>>> GetAll(
        int? vehicleId, int? driverId, DateTime? from, DateTime? to, string? search)
    {
        var records = await _fuel.GetFilteredAsync(vehicleId, driverId, from, to, search);
        return records.Select(ToResponse).ToList();
    }

    /// <summary>Get one fuel record.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(FuelRecordResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FuelRecordResponse>> Get(int id)
    {
        var record = await _fuel.GetByIdAsync(id);
        if (record is null) return NotFound();
        return ToResponse(record);
    }

    /// <summary>Total litres and cost, grouped by vehicle (optionally for one date range).</summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(List<FuelSummaryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<FuelSummaryResponse>>> Summary(DateTime? from, DateTime? to)
    {
        var items = await _fuel.GetSummaryAsync(from, to);
        return items.Select(s => new FuelSummaryResponse
        {
            VehicleId = s.VehicleId,
            VehiclePlate = s.VehiclePlate,
            Refuels = s.Refuels,
            TotalQuantity = s.TotalQuantity,
            TotalCost = s.TotalCost
        }).ToList();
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
        await _fuel.CreateAsync(record);

        var created = await _fuel.GetByIdAsync(record.FuelRecordID);
        return CreatedAtAction(nameof(Get), new { id = record.FuelRecordID }, ToResponse(created!));
    }

    /// <summary>Replace a fuel record.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, FuelRecordRequest input)
    {
        var saved = await _fuel.GetByIdAsync(id);
        if (saved is null) return NotFound();

        await ValidateRefsAsync(input);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        Apply(saved, input);
        await _fuel.UpdateAsync(saved);
        return NoContent();
    }

    /// <summary>Delete a fuel record.</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _fuel.DeleteIfExistsAsync(id))
            return NotFound();

        return NoContent();
    }

    private static FuelRecordResponse ToResponse(FuelRecord f) => new()
    {
        FuelRecordId = f.FuelRecordID,
        VehicleId = f.VehicleID,
        VehiclePlate = f.Vehicle?.PlateNumber ?? string.Empty,
        DriverId = f.DriverID,
        DriverName = f.Driver?.FullName,
        DeliveryId = f.DeliveryID,
        FuelDate = f.FuelDate,
        Quantity = f.Quantity,
        Cost = f.Cost,
        MileageAtRefuel = f.MileageAtRefuel,
        FuelStation = f.FuelStation
    };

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
        var (vehicleExists, driverExists, deliveryExists) =
            await _fuel.ValidateReferencesAsync(input.VehicleId, input.DriverId, input.DeliveryId);

        if (!vehicleExists) ModelState.AddModelError(nameof(FuelRecordRequest.VehicleId), "Vehicle not found.");
        if (!driverExists) ModelState.AddModelError(nameof(FuelRecordRequest.DriverId), "Driver not found.");
        if (!deliveryExists) ModelState.AddModelError(nameof(FuelRecordRequest.DeliveryId), "Delivery not found.");
    }
}
