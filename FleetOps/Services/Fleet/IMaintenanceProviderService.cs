using FleetOps.Models;

namespace FleetOps.Services.Fleet;

public interface IMaintenanceProviderService
{
    Task<List<MaintenanceProvider>> GetAllAsync(string? search);
    Task<MaintenanceProvider?> GetByIdAsync(int id);
    Task CreateAsync(MaintenanceProvider provider);
    Task UpdateAsync(MaintenanceProvider provider);
    Task<bool> DeleteAsync(int id);
}