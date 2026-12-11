using FleetOps.Data;
using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using System.Security.Claims;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/expenses")]
[Authorize(Roles = "Admin,FleetManager,Dispatcher,Driver")]
public class ExpensesApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ExpensesApiController(ApplicationDbContext db) => _db = db;

    private static readonly Expression<Func<Expense, ExpenseDto>> ToDto = e => new ExpenseDto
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
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Expenses.AsNoTracking().AsQueryable();

        if (User.IsInRole("Driver"))
        {
            var myDriverId = await GetMyDriverIdAsync();
            if (myDriverId is null) return Forbid();
            query = query.Where(e => e.DriverID == myDriverId);
        }
        else if (driverId != null)
        {
            query = query.Where(e => e.DriverID == driverId);
        }

        if (vehicleId != null) query = query.Where(e => e.VehicleID == vehicleId);
        if (deliveryId != null) query = query.Where(e => e.DeliveryID == deliveryId);

        return await query
            .OrderByDescending(e => e.ExpenseDate).ThenByDescending(e => e.ExpenseID)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(ToDto)
            .ToListAsync();
    }

    /// <summary>Gets one expense. Drivers can only open their own.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ExpenseDto>> Get(int id)
    {
        var query = _db.Expenses.AsNoTracking().Where(e => e.ExpenseID == id);

        if (User.IsInRole("Driver"))
        {
            var myDriverId = await GetMyDriverIdAsync();
            query = query.Where(e => e.DriverID == myDriverId);
        }

        var dto = await query.Select(ToDto).FirstOrDefaultAsync();
        return dto is null ? NotFound() : dto;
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

            var assigned = await _db.DeliveryAssignments.AnyAsync(a =>
                a.DeliveryId == input.DeliveryID &&
                a.DriverId == driverId &&
                a.VehicleId == input.VehicleID &&
                a.Status != AssignmentStatus.Cancelled);

            if (!assigned)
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

        if (!await _db.Vehicles.AnyAsync(v => v.VehicleId == input.VehicleID))
            ModelState.AddModelError(nameof(input.VehicleID), "Vehicle not found.");
        if (!await _db.Drivers.AnyAsync(d => d.DriverId == driverId))
            ModelState.AddModelError(nameof(input.DriverID), "Driver not found.");
        if (!await _db.Deliveries.AnyAsync(d => d.DeliveryId == input.DeliveryID))
            ModelState.AddModelError(nameof(input.DeliveryID), "Delivery not found.");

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

        _db.Expenses.Add(expense);
        await _db.SaveChangesAsync();

        var dto = await _db.Expenses.AsNoTracking()
            .Where(e => e.ExpenseID == expense.ExpenseID).Select(ToDto).FirstAsync();

        return CreatedAtAction(nameof(Get), new { id = expense.ExpenseID }, dto);
    }

    /// <summary>Edits type, amount, date and description (Admin / FleetManager only).</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,FleetManager")]
    public async Task<IActionResult> Update(int id, UpdateExpenseDto input)
    {
        var saved = await _db.Expenses.FindAsync(id);
        if (saved is null) return NotFound();

        saved.ExpenseType = input.ExpenseType.Trim();
        saved.Amount = input.Amount;
        saved.ExpenseDate = input.ExpenseDate;
        saved.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();

        await _db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Deletes an expense (Admin / FleetManager only).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,FleetManager")]
    public async Task<IActionResult> Delete(int id)
    {
        var saved = await _db.Expenses.FindAsync(id);
        if (saved is null) return NotFound();

        _db.Expenses.Remove(saved);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<int?> GetMyDriverIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await _db.Drivers
            .Where(d => d.ApplicationUserId == userId)
            .Select(d => (int?)d.DriverId)
            .FirstOrDefaultAsync();
    }
}