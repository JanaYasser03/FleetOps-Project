using FleetOps.Data;
using FleetOps.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Fleet;

public class ExpenseService : IExpenseService
{
    private readonly ApplicationDbContext _db;

    public ExpenseService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Expense>> GetAllAsync(string? search)
    {
        var query = _db.Expenses
            .Include(e => e.Vehicle)
            .Include(e => e.Driver)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(e => e.ExpenseType.Contains(text)
                                  || e.Vehicle!.PlateNumber.Contains(text)
                                  || (e.Description != null && e.Description.Contains(text)));
        }

        return await query.OrderByDescending(e => e.ExpenseDate).ToListAsync();
    }

    public async Task<List<Expense>> GetFilteredAsync(int? vehicleId, int? driverId, int? deliveryId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Expenses.AsNoTracking().AsQueryable();
        if (driverId != null) query = query.Where(e => e.DriverID == driverId);
        if (vehicleId != null) query = query.Where(e => e.VehicleID == vehicleId);
        if (deliveryId != null) query = query.Where(e => e.DeliveryID == deliveryId);

        return await query
            .OrderByDescending(e => e.ExpenseDate).ThenByDescending(e => e.ExpenseID)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync();
    }

    public async Task<Expense?> GetByIdAsync(int id)
    {
        return await _db.Expenses
            .Include(e => e.Vehicle)
            .Include(e => e.Driver)
            .FirstOrDefaultAsync(e => e.ExpenseID == id);
    }

    public async Task<Expense?> GetByIdForDriverAsync(int id, int driverId)
    {
        return await _db.Expenses.AsNoTracking()
            .FirstOrDefaultAsync(e => e.ExpenseID == id && e.DriverID == driverId);
    }

    public async Task<int?> GetDriverIdByUserIdAsync(string userId)
    {
        return await _db.Drivers
            .Where(d => d.ApplicationUserId == userId)
            .Select(d => (int?)d.DriverId)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> IsDeliveryAssignedAsync(int deliveryId, int driverId, int vehicleId)
    {
        return await _db.DeliveryAssignments.AnyAsync(a =>
            a.DeliveryId == deliveryId &&
            a.DriverId == driverId &&
            a.VehicleId == vehicleId &&
            a.Status != AssignmentStatus.Cancelled);
    }

    public async Task<(bool VehicleExists, bool DriverExists, bool DeliveryExists)> ValidateReferencesAsync(
        int vehicleId, int driverId, int deliveryId)
    {
        var vehicleExists = await _db.Vehicles.AnyAsync(v => v.VehicleId == vehicleId);
        var driverExists = await _db.Drivers.AnyAsync(d => d.DriverId == driverId);
        var deliveryExists = await _db.Deliveries.AnyAsync(d => d.DeliveryId == deliveryId);
        return (vehicleExists, driverExists, deliveryExists);
    }

    public async Task CreateAsync(Expense expense)
    {
        _db.Expenses.Add(expense);
        await _db.SaveChangesAsync();
    }

    public async Task<bool> UpdateAsync(int id, string expenseType, decimal amount, DateTime expenseDate, string? description)
    {
        var saved = await _db.Expenses.FindAsync(id);
        if (saved is null) return false;

        saved.ExpenseType = expenseType.Trim();
        saved.Amount = amount;
        saved.ExpenseDate = expenseDate;
        saved.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task UpdateAsync(Expense expense)
    {
        var saved = await _db.Expenses.FindAsync(expense.ExpenseID);
        if (saved == null) return;

        saved.VehicleID = expense.VehicleID;
        saved.DriverID = expense.DriverID;
        saved.DeliveryID = expense.DeliveryID;
        saved.ExpenseType = expense.ExpenseType;
        saved.Amount = expense.Amount;
        saved.ExpenseDate = expense.ExpenseDate;
        saved.Description = expense.Description;

        await _db.SaveChangesAsync();
    }

    public async Task<bool> DeleteIfExistsAsync(int id)
    {
        var expense = await _db.Expenses.FindAsync(id);
        if (expense is null) return false;

        _db.Expenses.Remove(expense);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task DeleteAsync(int id)
    {
        var expense = await _db.Expenses.FindAsync(id);
        if (expense == null) return;

        _db.Expenses.Remove(expense);
        await _db.SaveChangesAsync();
    }
}