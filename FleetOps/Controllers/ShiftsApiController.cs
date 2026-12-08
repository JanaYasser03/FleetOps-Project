using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/shifts")]
[Authorize(Roles = "Admin,FleetManager")]
public class ShiftsApiController : ControllerBase
{
    private readonly IDriverShiftService _shifts;
    private readonly IDriverService _drivers;

    public ShiftsApiController(IDriverShiftService shifts, IDriverService drivers)
    {
        _shifts = shifts;
        _drivers = drivers;
    }

    [HttpGet]
    public async Task<ActionResult<List<DriverShift>>> GetAll(int? driverId, ShiftStatus? status)
        => await _shifts.GetAllAsync(driverId, status);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DriverShift>> Get(int id)
    {
        var shift = await _shifts.GetByIdAsync(id);
        if (shift is null) return NotFound();
        return shift;
    }

    [HttpPost]
    public async Task<ActionResult<DriverShift>> Create(DriverShift shift)
    {
        shift.ShiftId = 0;
        shift.Driver = null;

        await ValidateAsync(shift, excludeShiftId: null);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        await _shifts.CreateAsync(shift);
        return CreatedAtAction(nameof(Get), new { id = shift.ShiftId }, shift);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, DriverShift shift)
    {
        if (await _shifts.GetByIdAsync(id) is null) return NotFound();
        shift.ShiftId = id;
        shift.Driver = null;

        await ValidateAsync(shift, excludeShiftId: id);
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        await _shifts.UpdateAsync(shift);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (await _shifts.GetByIdAsync(id) is null) return NotFound();
        await _shifts.DeleteAsync(id);
        return NoContent();
    }

    private async Task ValidateAsync(DriverShift shift, int? excludeShiftId)
    {
        if (await _drivers.GetByIdAsync(shift.DriverId) is null)
        {
            ModelState.AddModelError(nameof(DriverShift.DriverId), "Driver not found.");
            return;
        }

        if (shift.Status != ShiftStatus.Cancelled && shift.EndTime > shift.StartTime &&
            await _shifts.HasOverlapAsync(shift.DriverId, shift.StartTime, shift.EndTime, excludeShiftId))
        {
            ModelState.AddModelError(nameof(DriverShift.StartTime),
                "This driver already has a shift that overlaps this time range.");
        }
    }
}
