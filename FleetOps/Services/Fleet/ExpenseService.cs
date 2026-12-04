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

    public async Task<Expense?> GetByIdAsync(int id)
    {
        return await _db.Expenses
            .Include(e => e.Vehicle)
            .Include(e => e.Driver)
            .FirstOrDefaultAsync(e => e.ExpenseId == id);
    }

    public async Task CreateAsync(Expense expense)
    {
        _db.Expenses.Add(expense);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(Expense expense)
    {
        var saved = await _db.Expenses.FindAsync(expense.ExpenseId);
        if (saved == null) return;

        saved.VehicleId = expense.VehicleId;
        saved.DriverId = expense.DriverId;
        saved.DeliveryId = expense.DeliveryId;
        saved.ExpenseType = expense.ExpenseType;
        saved.Amount = expense.Amount;
        saved.ExpenseDate = expense.ExpenseDate;
        saved.Description = expense.Description;

        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var expense = await _db.Expenses.FindAsync(id);
        if (expense == null) return;

        _db.Expenses.Remove(expense);
        await _db.SaveChangesAsync();
    }
}