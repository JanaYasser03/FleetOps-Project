using FleetOps.Models;

namespace FleetOps.Services.Fleet;

public interface IMaintenanceService
{
    Task<List<MaintenanceRecord>> GetAllAsync(string? search, MaintenanceStatus? status);
    Task<List<MaintenanceRecord>> GetFilteredAsync(int? vehicleId, MaintenanceStatus? status);
    Task<MaintenanceRecord?> GetByIdAsync(int id);
    Task<List<MaintenanceProvider>> GetActiveProvidersAsync();
    Task<(bool VehicleExists, bool ProviderExists)> ValidateReferencesAsync(int vehicleId, int providerId);
    Task CreateAsync(MaintenanceRecord record);
    Task<bool> UpdateIfExistsAsync(int id, MaintenanceRecord input);
    Task UpdateAsync(MaintenanceRecord record);
    Task<bool> DeleteIfExistsAsync(int id);
    Task DeleteAsync(int id);
}