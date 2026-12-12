using FleetOps.Data;
using FleetOps.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Deliveries;

public class AssignmentService : IAssignmentService
{
    private readonly ApplicationDbContext _db;
    private readonly IDeliveryService _deliveries;

    public AssignmentService(ApplicationDbContext db, IDeliveryService deliveries)
    {
        _db = db;
        _deliveries = deliveries;
    }

    public async Task<List<DeliveryAssignment>> GetFilteredAsync(
        AssignmentStatus? status, int? deliveryId, int? driverId)
    {
        var query = _db.DeliveryAssignments
            .AsNoTracking()
            .Include(a => a.Delivery)
            .Include(a => a.Vehicle)
            .Include(a => a.Driver)
            .AsQueryable();

        if (status.HasValue) query = query.Where(a => a.Status == status.Value);
        if (deliveryId.HasValue) query = query.Where(a => a.DeliveryId == deliveryId.Value);
        if (driverId.HasValue) query = query.Where(a => a.DriverId == driverId.Value);

        return await query.OrderByDescending(a => a.AssignedAt).ToListAsync();
    }

    public async Task<DeliveryAssignment?> GetByIdAsync(int id)
    {
        return await _db.DeliveryAssignments
            .AsNoTracking()
            .Include(a => a.Delivery)
            .Include(a => a.Vehicle)
            .Include(a => a.Driver)
            .FirstOrDefaultAsync(a => a.AssignmentId == id);
    }

    public async Task<(string? Error, DeliveryAssignment? Created)> CreateAsync(
        int deliveryId, int vehicleId, int driverId, string? reason, string userId)
    {
        var error = await _deliveries.AssignAsync(deliveryId, vehicleId, driverId, userId);
        if (error is not null) return (error, null);

        var created = await _db.DeliveryAssignments
            .Include(a => a.Delivery)
            .Include(a => a.Vehicle)
            .Include(a => a.Driver)
            .Where(a => a.DeliveryId == deliveryId)
            .OrderByDescending(a => a.AssignmentId)
            .FirstAsync();

        created.Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        var delivery = await _db.Deliveries.FirstAsync(d => d.DeliveryId == created.DeliveryId);
        DeliveryTimeline.Note(_db, delivery, userId,
            $"Assigned {created.Vehicle?.PlateNumber ?? "vehicle"} to {created.Driver?.FullName ?? "driver"}" +
            (string.IsNullOrWhiteSpace(reason) ? "." : $": {reason.Trim()}"));
        await _db.SaveChangesAsync();

        return (null, created);
    }

    public async Task<AssignmentOperationResult> UpdateAsync(
        int id, int vehicleId, int driverId, string? reason, string userId)
    {
        var errors = new Dictionary<string, string>();
        var assignment = await _db.DeliveryAssignments
            .Include(a => a.Vehicle)
            .Include(a => a.Driver)
            .FirstOrDefaultAsync(a => a.AssignmentId == id);

        if (assignment is null)
            return new AssignmentOperationResult(false, false, null, errors, null);

        if (assignment.Status != AssignmentStatus.Assigned)
            return new AssignmentOperationResult(true, true,
                $"Only an Assigned assignment can be changed (this one is {assignment.Status}).", errors, null);

        if (vehicleId != assignment.VehicleId)
        {
            var vehicles = await _deliveries.GetAvailableVehiclesAsync(assignment.DeliveryId);
            if (!vehicles.Any(v => v.VehicleId == vehicleId))
                errors["VehicleId"] = "This vehicle is not available for the delivery (status, capacity or another delivery at the same time).";
        }

        if (driverId != assignment.DriverId)
        {
            var drivers = await _deliveries.GetAvailableDriversAsync(assignment.DeliveryId);
            if (!drivers.Any(d => d.DriverId == driverId))
                errors["DriverId"] = "This driver is not available for the delivery (shift, licence or another delivery at the same time).";
        }

        if (errors.Count > 0)
            return new AssignmentOperationResult(true, false, null, errors, null);

        var previous = $"{assignment.Vehicle?.PlateNumber ?? "?"} / {assignment.Driver?.FullName ?? "?"}";

        assignment.VehicleId = vehicleId;
        assignment.DriverId = driverId;
        assignment.Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();

        var nextVehicle = await _db.Vehicles.Where(v => v.VehicleId == vehicleId)
            .Select(v => v.PlateNumber).FirstOrDefaultAsync() ?? $"vehicle {vehicleId}";
        var nextDriver = await _db.Drivers.Where(d => d.DriverId == driverId)
            .Select(d => d.FullName).FirstOrDefaultAsync() ?? $"driver {driverId}";

        var delivery = await _db.Deliveries.FirstAsync(d => d.DeliveryId == assignment.DeliveryId);
        DeliveryTimeline.Note(_db, delivery, userId,
            $"Assignment changed from {previous} to {nextVehicle} / {nextDriver}" +
            (assignment.Reason is null ? "." : $": {assignment.Reason}"));

        await _db.SaveChangesAsync();
        return new AssignmentOperationResult(true, false, null, errors, assignment);
    }

    public async Task<(bool Found, string? ConflictError, string? BadRequestError)> CancelAsync(
        int id, string? reason, string userId)
    {
        var assignment = await _db.DeliveryAssignments.FirstOrDefaultAsync(a => a.AssignmentId == id);
        if (assignment is null) return (false, null, null);

        if (assignment.Status == AssignmentStatus.InProgress)
            return (true, "This assignment is already in progress, so it cannot be cancelled. Mark the delivery delivered or failed instead.", null);

        if (assignment.Status != AssignmentStatus.Assigned)
            return (true, $"This assignment is already {assignment.Status} and cannot be cancelled.", null);

        if (string.IsNullOrWhiteSpace(reason))
            return (true, null, "Please give the reason for cancelling the assignment.");

        assignment.Reason = reason.Trim();

        var error = await _deliveries.ChangeStatusAsync(
            assignment.DeliveryId, DeliveryStatus.Pending, userId, $"Assignment cancelled: {assignment.Reason}");

        return error is not null ? (true, error, null) : (true, null, null);
    }
}
