using FleetOps.Models;

namespace FleetOps.Services.Deliveries;

public record AssignmentOperationResult(
    bool Found,
    bool IsConflict,
    string? ConflictMessage,
    Dictionary<string, string> FieldErrors,
    DeliveryAssignment? Assignment);

public interface IAssignmentService
{
    Task<List<DeliveryAssignment>> GetFilteredAsync(AssignmentStatus? status, int? deliveryId, int? driverId);
    Task<DeliveryAssignment?> GetByIdAsync(int id);
    Task<(string? Error, DeliveryAssignment? Created)> CreateAsync(int deliveryId, int vehicleId, int driverId, string? reason, string userId);
    Task<AssignmentOperationResult> UpdateAsync(int id, int vehicleId, int driverId, string? reason, string userId);
    Task<(bool Found, string? ConflictError, string? BadRequestError)> CancelAsync(int id, string? reason, string userId);
}
