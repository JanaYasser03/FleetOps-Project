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
    /// Vehicles that are Available, can carry the required capacity, and do NOT have an expired
    /// Registration or Insurance. Smallest suitable vehicle first.
    /// Overlapping deliveries / maintenance are checked by the delivery and recommendation features.
    /// </summary>
    Task<List<Vehicle>> GetAvailableVehiclesAsync(decimal requiredCapacity, DateOnly asOf);

    /// <summary>
    /// Call this again when a dispatcher CONFIRMS an assignment (availability may have changed since the recommendation).
    /// Returns null when the vehicle can be assigned, otherwise a short reason to show to the user.
    /// </summary>
    Task<string?> GetAssignmentBlockReasonAsync(int vehicleId);

    /// <summary>Most recent deliveries this vehicle was assigned to, newest first (assignment history).</summary>
    Task<List<DeliveryAssignment>> GetAssignmentHistoryAsync(int vehicleId, int take = 15);
}
