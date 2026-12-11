using FleetOps.Models;

namespace FleetOps.Services.Fleet;

public interface IExpenseService
{
    Task<List<Expense>> GetAllAsync(string? search);
    Task<Expense?> GetByIdAsync(int id);
    Task CreateAsync(Expense expense);
    Task UpdateAsync(Expense expense);
    Task DeleteAsync(int id);
}