using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/vehicles")]
[Authorize(Roles = "Admin,FleetManager")]
public class VehiclesApiController : ControllerBase
{
    private readonly IVehicleService _vehicles;
    public VehiclesApiController(IVehicleService vehicles) => _vehicles = vehicles;

    [HttpGet]
    public async Task<ActionResult<List<Vehicle>>> GetAll(string? search, VehicleStatus? status)
        => await _vehicles.GetAllAsync(search, status);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<Vehicle>> Get(int id)
    {
        var vehicle = await _vehicles.GetByIdAsync(id);
        if (vehicle is null) return NotFound();
        return vehicle;
    }

    [HttpPost]
    public async Task<ActionResult<Vehicle>> Create(Vehicle vehicle)
    {
        vehicle.VehicleId = 0;
        vehicle.Documents.Clear();
        vehicle.MaintenanceRecords.Clear();

        if (await _vehicles.PlateNumberExistsAsync(vehicle.PlateNumber))
            ModelState.AddModelError(nameof(Vehicle.PlateNumber), "A vehicle with this plate number already exists.");
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        await _vehicles.CreateAsync(vehicle);
        return CreatedAtAction(nameof(Get), new { id = vehicle.VehicleId }, vehicle);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, Vehicle vehicle)
    {
        if (await _vehicles.GetByIdAsync(id) is null) return NotFound();
        vehicle.VehicleId = id;

        if (await _vehicles.PlateNumberExistsAsync(vehicle.PlateNumber, id))
            ModelState.AddModelError(nameof(Vehicle.PlateNumber), "Another vehicle already uses this plate number.");
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        await _vehicles.UpdateAsync(vehicle);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (await _vehicles.GetByIdAsync(id) is null) return NotFound();
        if (!await _vehicles.DeleteAsync(id))
            return Conflict(new { message = "Vehicle is used by deliveries, maintenance or cost records. Set its status to OutOfService instead." });
        return NoContent();
    }
}
