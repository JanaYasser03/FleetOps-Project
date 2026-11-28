using FleetOps.Models;

namespace FleetOps.Services.Fleet;

public interface IVehicleService
{
    Task<List<Vehicle>> GetAllAsync(string? search, VehicleStatus? status);
    Task<Vehicle?> GetByIdAsync(int id);
    Task<bool> PlateNumberExistsAsync(string plateNumber, int? excludeVehicleId = null);
    Task CreateAsync(Vehicle vehicle);
    Task UpdateAsync(Vehicle vehicle);

    /// <summary>Returns false when the vehicle cannot be deleted because other records still use it.</summary>
    Task<bool> DeleteAsync(int id);

    /// <summary>
    /// Used by the recommendation / assignment features.
    /// Vehicles that are Available and can carry the required capacity, smallest suitable vehicle first.
    /// </summary>
    Task<List<Vehicle>> GetAvailableVehiclesAsync(decimal requiredCapacity);
}
