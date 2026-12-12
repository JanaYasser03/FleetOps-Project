using FleetOps.Models;

namespace FleetOps.Services.Deliveries;

public interface IDeliveryService
{
    Task<List<Delivery>> GetAllAsync(string? search, DeliveryStatus? status, bool delayedOnly = false);
    Task<List<Delivery>> GetFilteredAsync(string? search, DeliveryStatus? status, int? customerId);
    Task<Delivery?> GetByIdAsync(int id);
    Task<bool> CustomerExistsAsync(int customerId);
    Task<List<Customer>> GetCustomersAsync();

    /// Creates a Pending delivery with its items and writes the first history row. Returns the new id.
    Task<int> CreateAsync(Delivery delivery, string userId);

    /// Vehicles/drivers that can take this delivery: the team's availability lists, minus anyone
    /// already on another active delivery whose time window overlaps this one.
    Task<List<Vehicle>> GetAvailableVehiclesAsync(int deliveryId);
    Task<List<Driver>> GetAvailableDriversAsync(int deliveryId);

    /// Assigns a vehicle and driver to a Pending delivery. Returns null on success, otherwise the error text.
    Task<string?> AssignAsync(int deliveryId, int vehicleId, int driverId, string userId);

    /// Swaps the vehicle and/or driver of a delivery that is already Assigned or InTransit.
    /// The old assignment is closed and a new one opened, with a history note. Returns null on success.
    Task<string?> ReassignAsync(int deliveryId, int vehicleId, int driverId, string userId, string? reason);

    /// Moves the delivery to a new status (Assigned is only reachable through AssignAsync).
    /// Writes a DeliveryStatusHistory row. Returns null on success, otherwise the error text.
    Task<string?> ChangeStatusAsync(int deliveryId, DeliveryStatus newStatus, string userId, string? notes);

    /// Cancels the delivery (reason required) and closes its active assignment. Returns null on success.
    Task<string?> CancelAsync(int deliveryId, string userId, string reason);

    /// True when the customer has a Paid payment for the delivery. Staff cannot prepare it before that.
    Task<bool> IsPaidAsync(int deliveryId);

    /// Statuses the delivery may move to from its current status (for the status dropdown).
    List<DeliveryStatus> GetAllowedNextStatuses(DeliveryStatus current);
}
