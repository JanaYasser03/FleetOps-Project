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

    /// <summary>Lists expenses (newest first). Drivers only see their own.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ExpenseDto>>> GetAll(
        int? vehicleId, int? driverId, int? deliveryId, int page = 1, int pageSize = 50)
    {
        if (User.IsInRole("Driver"))
        {
            var myDriverId = await GetMyDriverIdAsync();
            if (myDriverId is null) return Forbid();
            driverId = myDriverId;
        }

        var items = await _expenses.GetFilteredAsync(vehicleId, driverId, deliveryId, page, pageSize);
        return items.Select(ToDto).ToList();
    }

    /// <summary>Gets one expense. Drivers can only open their own.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ExpenseDto>> Get(int id)
    {
        Expense? item;
        if (User.IsInRole("Driver"))
        {
            var myDriverId = await GetMyDriverIdAsync();
            if (myDriverId is null) return Forbid();
            item = await _expenses.GetByIdForDriverAsync(id, myDriverId.Value);
        }
        else
        {
            item = await _expenses.GetByIdAsync(id);
        }

        return item is null ? NotFound() : ToDto(item);
    }

    /// <summary>Records an expense. Drivers: the driver is taken from the account, and the delivery must be assigned to them with that vehicle.</summary>
    [HttpPost]
    public async Task<ActionResult<ExpenseDto>> Create(CreateExpenseDto input)
    {
        int driverId;

        if (User.IsInRole("Driver"))
        {
            var myDriverId = await GetMyDriverIdAsync();
            if (myDriverId is null) return Forbid();
            driverId = myDriverId.Value;

            if (!await _expenses.IsDeliveryAssignedAsync(input.DeliveryID, driverId, input.VehicleID))
            {
                ModelState.AddModelError(nameof(input.DeliveryID),
                    "This delivery is not assigned to you with this vehicle.");
                return ValidationProblem(ModelState);
            }
        }
        else
        {
            if (input.DriverID is null or < 1)
            {
                ModelState.AddModelError(nameof(input.DriverID), "Please choose a driver.");
                return ValidationProblem(ModelState);
            }
            driverId = input.DriverID.Value;
        }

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
    [Authorize(Roles = "Admin,FleetManager")]
    public async Task<IActionResult> Update(int id, UpdateExpenseDto input)
    {
        if (!await _expenses.UpdateAsync(id, input.ExpenseType, input.Amount, input.ExpenseDate, input.Description))
            return NotFound();

        return NoContent();
    }

    /// <summary>Deletes an expense (Admin / FleetManager only).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,FleetManager")]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _expenses.DeleteIfExistsAsync(id))
            return NotFound();

        return NoContent();
    }

    private async Task<int?> GetMyDriverIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        return await _expenses.GetDriverIdByUserIdAsync(userId);
    }
}