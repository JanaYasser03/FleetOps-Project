using FleetOps.Models;

namespace FleetOps.Services.Fleet;

public record FuelSummaryItem(
    int VehicleId,
    string VehiclePlate,
    int Refuels,
    decimal TotalQuantity,
    decimal TotalCost);

public interface IFuelService
{
    Task<List<FuelRecord>> GetAllAsync(string? search);
    Task<List<FuelRecord>> GetFilteredAsync(int? vehicleId, int? driverId, DateTime? from, DateTime? to, string? search);
    Task<FuelRecord?> GetByIdAsync(int id);
    Task<List<FuelSummaryItem>> GetSummaryAsync(DateTime? from, DateTime? to);
    Task<(bool VehicleExists, bool DriverExists, bool DeliveryExists)> ValidateReferencesAsync(int vehicleId, int driverId, int deliveryId);
    Task CreateAsync(FuelRecord record);
    Task UpdateAsync(FuelRecord record);
    Task<bool> DeleteIfExistsAsync(int id);
    Task DeleteAsync(int id);
}