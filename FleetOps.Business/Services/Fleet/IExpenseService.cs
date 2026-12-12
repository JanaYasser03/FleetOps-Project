using FleetOps.Models;

namespace FleetOps.Services.Fleet;

public interface IExpenseService
{
    Task<List<Expense>> GetAllAsync(string? search);
    Task<List<Expense>> GetFilteredAsync(int? vehicleId, int? driverId, int? deliveryId, int page, int pageSize);
    Task<Expense?> GetByIdAsync(int id);
    Task<Expense?> GetByIdForDriverAsync(int id, int driverId);
    Task<int?> GetDriverIdByUserIdAsync(string userId);
    Task<bool> IsDeliveryAssignedAsync(int deliveryId, int driverId, int vehicleId);
    Task<(bool VehicleExists, bool DriverExists, bool DeliveryExists)> ValidateReferencesAsync(int vehicleId, int driverId, int deliveryId);
    Task CreateAsync(Expense expense);
    Task<bool> UpdateAsync(int id, string expenseType, decimal amount, DateTime expenseDate, string? description);
    Task UpdateAsync(Expense expense);
    Task<bool> DeleteIfExistsAsync(int id);
    Task DeleteAsync(int id);
}