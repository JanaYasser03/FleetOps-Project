using FleetOps.Models;

namespace FleetOps.Services.Fleet;

public interface IVehicleDocumentService
{
    Task<List<VehicleDocument>> GetFilteredAsync(int? vehicleId, DocumentType? type, int? expiringInDays);
    Task<VehicleDocument?> GetByIdAsync(int id);
    Task<bool> VehicleExistsAsync(int vehicleId);
    Task CreateAsync(VehicleDocument document);
    Task UpdateAsync(VehicleDocument document);
    Task DeleteAsync(int id);

    /// <summary>Documents that are already expired or expire within the next N days (for the dashboard).</summary>
    Task<List<VehicleDocument>> GetExpiringAsync(int withinDays);
}
