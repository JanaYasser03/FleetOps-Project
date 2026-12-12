using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/expenses")]
[Authorize(Roles = "Admin,FleetManager")]
public class ExpensesApiController : ControllerBase
{
    private readonly IExpenseService _expenses;

    public ExpensesApiController(IExpenseService expenses) => _expenses = expenses;

    private static ExpenseDto ToDto(Expense e) => new()
    {
        ExpenseID = e.ExpenseID,
        VehicleID = e.VehicleID,
        DriverID = e.DriverID,
        DeliveryID = e.DeliveryID,
        ApplicationUserID = e.ApplicationUserID,
        ExpenseType = e.ExpenseType,
        Amount = e.Amount,
        ExpenseDate = e.ExpenseDate,
        Description = e.Description
    };

    /// <summary>Lists expenses (newest first).</summary>
    [HttpGet]
    public async Task<ActionResult<List<ExpenseDto>>> GetAll(
        int? vehicleId, int? driverId, int? deliveryId, int page = 1, int pageSize = 50)
    {
        var items = await _expenses.GetFilteredAsync(vehicleId, driverId, deliveryId, page, pageSize);
        return items.Select(ToDto).ToList();
    }

    /// <summary>Gets one expense.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ExpenseDto>> Get(int id)
    {
        var item = await _expenses.GetByIdAsync(id);
        return item is null ? NotFound() : ToDto(item);
    }

    /// <summary>Records an expense (Admin / FleetManager only).</summary>
    [HttpPost]
    public async Task<ActionResult<ExpenseDto>> Create(CreateExpenseDto input)
    {
        if (input.DriverID is null or < 1)
        {
            ModelState.AddModelError(nameof(input.DriverID), "Please choose a driver.");
            return ValidationProblem(ModelState);
        }

        var driverId = input.DriverID.Value;

        var (vehicleExists, driverExists, deliveryExists) =
            await _expenses.ValidateReferencesAsync(input.VehicleID, driverId, input.DeliveryID);
        if (!vehicleExists) ModelState.AddModelError(nameof(input.VehicleID), "Vehicle not found.");
        if (!driverExists) ModelState.AddModelError(nameof(input.DriverID), "Driver not found.");
        if (!deliveryExists) ModelState.AddModelError(nameof(input.DeliveryID), "Delivery not found.");

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var expense = new Expense
        {
            VehicleID = input.VehicleID,
            DriverID = driverId,
            DeliveryID = input.DeliveryID,
            ApplicationUserID = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
            ExpenseType = input.ExpenseType.Trim(),
            Amount = input.Amount,
            ExpenseDate = input.ExpenseDate ?? DateTime.UtcNow,
            Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim()
        };

        await _expenses.CreateAsync(expense);
        return CreatedAtAction(nameof(Get), new { id = expense.ExpenseID }, ToDto(expense));
    }

    /// <summary>Edits type, amount, date and description (Admin / FleetManager only).</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateExpenseDto input)
    {
        if (!await _expenses.UpdateAsync(id, input.ExpenseType, input.Amount, input.ExpenseDate, input.Description))
            return NotFound();

        return NoContent();
    }

    /// <summary>Deletes an expense (Admin / FleetManager only).</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _expenses.DeleteIfExistsAsync(id))
            return NotFound();

        return NoContent();
    }
}