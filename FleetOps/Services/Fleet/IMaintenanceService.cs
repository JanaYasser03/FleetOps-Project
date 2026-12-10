using FleetOps.Models;

namespace FleetOps.Services.Fleet;

public interface IMaintenanceService
{
    Task<List<MaintenanceRecord>> GetAllAsync(string? search, MaintenanceStatus? status);
    Task<MaintenanceRecord?> GetByIdAsync(int id);
    Task CreateAsync(MaintenanceRecord record);
    Task UpdateAsync(MaintenanceRecord record);
    Task DeleteAsync(int id);
}