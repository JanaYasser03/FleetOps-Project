using FleetOps.Data;
using FleetOps.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers.Api;

/// <summary>Fleet expenses. Shown in Swagger (Development) at /swagger.</summary>
[ApiController]
[Route("api/expenses")]
[Produces("application/json")]
[Authorize(Roles = "Admin,FleetManager")]
public class ExpensesApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public ExpensesApiController(ApplicationDbContext db) => _db = db;

    /// <summary>List expenses, newest first. All filters are optional.</summary>
    /// <param name="vehicleId">Only expenses of this vehicle.</param>
    /// <param name="expenseType">Only expenses of this type.</param>
    /// <param name="from">Expense date on or after this date.</param>
    /// <param name="to">Expense date on or before this date.</param>
    /// <param name="search">Part of the expense type or the description.</param>
    [HttpGet]
    [ProducesResponseType(typeof(List<ExpenseResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<ExpenseResponse>>> GetAll(
        int? vehicleId, string? expenseType, DateTime? from, DateTime? to, string? search)
    {
        var query = _db.Expenses.AsNoTracking().AsQueryable();

        if (vehicleId != null) query = query.Where(e => e.VehicleID == vehicleId);
        if (!string.IsNullOrWhiteSpace(expenseType)) query = query.Where(e => e.ExpenseType == expenseType);
        if (from != null) query = query.Where(e => e.ExpenseDate >= from.Value.Date);
        if (to != null) query = query.Where(e => e.ExpenseDate < to.Value.Date.AddDays(1));
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(e => e.ExpenseType.Contains(text)
                || (e.Description != null && e.Description.Contains(text)));
        }

        return await query
            .OrderByDescending(e => e.ExpenseDate).ThenByDescending(e => e.ExpenseID)
            .Select(e => new ExpenseResponse
            {
                ExpenseId = e.ExpenseID,
                VehicleId = e.VehicleID,
                VehiclePlate = e.Vehicle != null ? e.Vehicle.PlateNumber : null,
                DriverId = e.DriverID,
                DriverName = e.Driver != null ? e.Driver.FullName : null,
                DeliveryId = e.DeliveryID,
                ExpenseType = e.ExpenseType,
                Amount = e.Amount,
                ExpenseDate = e.ExpenseDate,
                Description = e.Description,
                RecordedBy = e.ApplicationUser != null ? e.ApplicationUser.FullName : null
            })
            .ToListAsync();
    }

    /// <summary>Get one expense.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ExpenseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ExpenseResponse>> Get(int id)
    {
        var expense = await _db.Expenses.AsNoTracking()
            .Where(e => e.ExpenseID == id)
            .Select(e => new ExpenseResponse
            {
                ExpenseId = e.ExpenseID,
                VehicleId = e.VehicleID,
                VehiclePlate = e.Vehicle != null ? e.Vehicle.PlateNumber : null,
                DriverId = e.DriverID,
                DriverName = e.Driver != null ? e.Driver.FullName : null,
                DeliveryId = e.DeliveryID,
                ExpenseType = e.ExpenseType,
                Amount = e.Amount,
                ExpenseDate = e.ExpenseDate,
                Description = e.Description,
                RecordedBy = e.ApplicationUser != null ? e.ApplicationUser.FullName : null
            })
            .FirstOrDefaultAsync();

        if (expense is null) return NotFound();
        return expense;
    }
}

public class ExpenseResponse
{
    public int ExpenseId { get; set; }
    public int VehicleId { get; set; }
    public string? VehiclePlate { get; set; }
    public int DriverId { get; set; }
    public string? DriverName { get; set; }
    public int DeliveryId { get; set; }
    public string ExpenseType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public DateTime ExpenseDate { get; set; }
    public string? Description { get; set; }
    public string? RecordedBy { get; set; }
}
