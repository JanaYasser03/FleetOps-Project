using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Deliveries;

public class DeliveryService : IDeliveryService
{
    // A delivery occupies [ScheduledDate, ScheduledDate + this many hours). Placeholder until the team agrees.
    public const int DefaultDurationHours = 4;

    /// <summary>Shown whenever staff try to prepare a delivery the customer has not paid for.</summary>
    public const string UnpaidMessage =
        "This delivery is not paid yet. The customer has to pay for it first, from their delivery page.";

    private static readonly Dictionary<DeliveryStatus, DeliveryStatus[]> AllowedTransitions = new()
    {
        [DeliveryStatus.Pending]   = new[] { DeliveryStatus.Assigned, DeliveryStatus.Cancelled },
        [DeliveryStatus.Assigned]  = new[] { DeliveryStatus.InTransit, DeliveryStatus.Pending, DeliveryStatus.Cancelled },
        [DeliveryStatus.InTransit] = new[] { DeliveryStatus.Delivered, DeliveryStatus.Failed },
        [DeliveryStatus.Failed]    = new[] { DeliveryStatus.Pending },
        [DeliveryStatus.Delivered] = Array.Empty<DeliveryStatus>(),
        [DeliveryStatus.Cancelled] = Array.Empty<DeliveryStatus>(),
    };

    private readonly ApplicationDbContext _db;
    private readonly IDriverService _driverService;
    private readonly IVehicleService _vehicleService;
    private readonly IDeliveryPricing _pricing;

    public DeliveryService(
        ApplicationDbContext db,
        IDriverService driverService,
        IVehicleService vehicleService,
        IDeliveryPricing pricing)
    {
        _db = db;
        _driverService = driverService;
        _vehicleService = vehicleService;
        _pricing = pricing;
    }

    public async Task<List<Delivery>> GetFilteredAsync(string? search, DeliveryStatus? status, int? customerId)
    {
        var query = _db.Deliveries.AsNoTracking().Include(d => d.Customer).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(d => d.PickupAddress.Contains(text)
                || d.DeliveryAddress.Contains(text)
                || (d.Customer != null && d.Customer.FullName.Contains(text)));
        }

        if (status.HasValue) query = query.Where(d => d.Status == status.Value);
        if (customerId.HasValue) query = query.Where(d => d.CustomerId == customerId.Value);

        return await query.OrderByDescending(d => d.ScheduledDate).ToListAsync();
    }

    public async Task<bool> CustomerExistsAsync(int customerId)
        => await _db.Customers.AnyAsync(c => c.CustomerId == customerId);

    public async Task<List<Delivery>> GetAllAsync(string? search, DeliveryStatus? status, bool delayedOnly = false)
    {
        var query = _db.Deliveries.Include(d => d.Customer).AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(d => d.PickupAddress.Contains(text)
                || d.DeliveryAddress.Contains(text)
                || d.Customer!.FullName.Contains(text));
        }

        if (status.HasValue)
        {
            query = query.Where(d => d.Status == status.Value);
        }

        if (delayedOnly)
        {
            // Same rule as Delivery.IsDelayed, written out so the database can filter it.
            var now = DateTime.Now;
            query = query.Where(d =>
                d.Status != DeliveryStatus.Delivered &&
                d.Status != DeliveryStatus.Cancelled &&
                d.Status != DeliveryStatus.Failed &&
                d.ScheduledDate < now);
        }

        return await query.OrderByDescending(d => d.ScheduledDate).ToListAsync();
    }

    public async Task<Delivery?> GetByIdAsync(int id)
    {
        return await _db.Deliveries
            .Include(d => d.Customer)
            .Include(d => d.Items)
            .Include(d => d.Assignments).ThenInclude(a => a.Vehicle)
            .Include(d => d.Assignments).ThenInclude(a => a.Driver)
            .Include(d => d.StatusHistory).ThenInclude(h => h.ChangedByUser)
            .Include(d => d.Payments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(d => d.DeliveryId == id);
    }

    public async Task<List<Customer>> GetCustomersAsync()
    {
        return await _db.Customers.OrderBy(c => c.FullName).ToListAsync();
    }

    public async Task<int> CreateAsync(Delivery delivery, string userId)
    {
        var now = DateTime.UtcNow;

        delivery.CreatedByUserId = userId;
        delivery.CreatedAt = now;
        delivery.Status = DeliveryStatus.Pending;
        delivery.DeliveredAt = null;

        // Every delivery is priced when it is created, so the customer can pay before it is prepared.
        delivery.TotalPrice = _pricing.PriceFor(delivery);

        delivery.StatusHistory.Add(new DeliveryStatusHistory
        {
            PreviousStatus = null,
            NewStatus = DeliveryStatus.Pending,
            ChangedAt = now,
            ChangedByUserId = userId,
            Notes = "Delivery created"
        });

        _db.Deliveries.Add(delivery);
        await _db.SaveChangesAsync();
        return delivery.DeliveryId;
    }

    public async Task<List<Vehicle>> GetAvailableVehiclesAsync(int deliveryId)
    {
        var delivery = await _db.Deliveries.AsNoTracking().FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);
        if (delivery == null) return new List<Vehicle>();

        // Team rule: Available status and enough capacity.
        var vehicles = await _vehicleService.GetAvailableVehiclesAsync(
            delivery.RequiredCapacity,
            DateOnly.FromDateTime(delivery.ScheduledDate));

        // Our rule: not on another active delivery at the same time.
        var busy = await BusyVehicleIdsAsync(delivery);
        return vehicles.Where(v => !busy.Contains(v.VehicleId)).ToList();
    }

    public async Task<List<Driver>> GetAvailableDriversAsync(int deliveryId)
    {
        var delivery = await _db.Deliveries.AsNoTracking().FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);
        if (delivery == null) return new List<Driver>();

        // Team rule: Active, valid licence, and a shift covering the whole window.
        var start = delivery.ScheduledDate;
        var end = start.AddHours((double)delivery.DurationHours);
        var drivers = await _driverService.GetAvailableDriversAsync(start, end);

        // Our rule: not on another active delivery at the same time.
        var busy = await BusyDriverIdsAsync(delivery);
        return drivers.Where(d => !busy.Contains(d.DriverId)).ToList();
    }

    public async Task<string?> AssignAsync(int deliveryId, int vehicleId, int driverId, string userId)
    {
        var delivery = await _db.Deliveries.FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);
        if (delivery == null) return "Delivery not found.";
        if (delivery.Status != DeliveryStatus.Pending)
            return $"Only Pending deliveries can be assigned (this one is {delivery.Status}).";

        if (!await IsPaidAsync(deliveryId))
            return UnpaidMessage;

        // Check again now, not only when the page was opened, so two dispatchers cannot double-book.
        var vehicles = await GetAvailableVehiclesAsync(deliveryId);
        if (!vehicles.Any(v => v.VehicleId == vehicleId))
            return "This vehicle is not available for the delivery (status, capacity or another delivery at the same time).";

        var drivers = await GetAvailableDriversAsync(deliveryId);
        if (!drivers.Any(d => d.DriverId == driverId))
            return "This driver is not available for the delivery (shift, licence or another delivery at the same time).";

        var now = DateTime.UtcNow;

        _db.DeliveryAssignments.Add(new DeliveryAssignment
        {
            DeliveryId = deliveryId,
            VehicleId = vehicleId,
            DriverId = driverId,
            AssignedByUserId = userId,
            AssignedAt = now,
            Status = AssignmentStatus.Assigned
        });

        AddHistory(delivery, DeliveryStatus.Assigned, userId, now, $"Vehicle {vehicleId}, driver {driverId}");
        delivery.Status = DeliveryStatus.Assigned;

        await _db.SaveChangesAsync();   // assignment + status + history are saved together
        return null;
    }

    public async Task<string?> ReassignAsync(int deliveryId, int vehicleId, int driverId, string userId, string? reason)
    {
        var delivery = await _db.Deliveries
            .Include(d => d.Assignments)
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

        if (delivery == null) return "Delivery not found.";

        if (delivery.Status != DeliveryStatus.Assigned && delivery.Status != DeliveryStatus.InTransit)
            return $"Only assigned or in-transit deliveries can be reassigned (this one is {delivery.Status}).";

        var current = delivery.Assignments
            .FirstOrDefault(a => a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress);

        if (current == null)
            return "This delivery has no active assignment to change. Use Assign instead.";

        // The delivery's own assignment is excluded from the availability checks, so swapping
        // back to the same vehicle or driver still works.
        var vehicles = await GetAvailableVehiclesAsync(deliveryId);
        if (!vehicles.Any(v => v.VehicleId == vehicleId))
            return "This vehicle is not available for the delivery (status, capacity or another delivery at the same time).";

        var drivers = await GetAvailableDriversAsync(deliveryId);
        if (!drivers.Any(d => d.DriverId == driverId))
            return "This driver is not available for the delivery (shift, licence or another delivery at the same time).";

        var now = DateTime.UtcNow;
        var newStatus = current.Status == AssignmentStatus.InProgress
            ? AssignmentStatus.InProgress
            : AssignmentStatus.Assigned;

        current.Status = AssignmentStatus.Cancelled;

        _db.DeliveryAssignments.Add(new DeliveryAssignment
        {
            DeliveryId = deliveryId,
            VehicleId = vehicleId,
            DriverId = driverId,
            AssignedByUserId = userId,
            AssignedAt = now,
            Status = newStatus
        });

        var note = $"Reassigned from vehicle {current.VehicleId}, driver {current.DriverId} to vehicle {vehicleId}, driver {driverId}";
        if (!string.IsNullOrWhiteSpace(reason))
            note += $" - {reason.Trim()}";

        AddHistory(delivery, delivery.Status, userId, now, note);

        await _db.SaveChangesAsync();
        return null;
    }

    public async Task<string?> ChangeStatusAsync(int deliveryId, DeliveryStatus newStatus, string userId, string? notes)
    {
        var delivery = await _db.Deliveries
            .Include(d => d.Assignments)
            .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);
        if (delivery == null) return "Delivery not found.";

        if (newStatus == DeliveryStatus.Assigned)
            return "Use the Assign page to assign a vehicle and driver.";

        if (!AllowedTransitions[delivery.Status].Contains(newStatus))
            return $"A {delivery.Status} delivery cannot change to {newStatus}.";

        if ((newStatus == DeliveryStatus.Cancelled || newStatus == DeliveryStatus.Failed)
            && string.IsNullOrWhiteSpace(notes))
            return "Please write a reason.";

        if (newStatus == DeliveryStatus.InTransit && !await IsPaidAsync(deliveryId))
            return UnpaidMessage;

        var now = DateTime.UtcNow;
        var active = delivery.Assignments.FirstOrDefault(a =>
            a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress);

        switch (newStatus)
        {
            case DeliveryStatus.InTransit:
                if (active == null) return "Assign a vehicle and driver first.";
                active.Status = AssignmentStatus.InProgress;
                active.StartedAt = now;
                break;

            case DeliveryStatus.Delivered:
                if (active != null)
                {
                    active.Status = AssignmentStatus.Completed;
                    active.CompletedAt = now;
                }
                delivery.DeliveredAt = now;
                break;

            case DeliveryStatus.Pending:      // un-assign, or retry after a failed delivery
            case DeliveryStatus.Cancelled:
            case DeliveryStatus.Failed:
                if (active != null) active.Status = AssignmentStatus.Cancelled;
                break;
        }

        AddHistory(delivery, newStatus, userId, now, notes);
        delivery.Status = newStatus;

        await _db.SaveChangesAsync();
        return null;
    }

    public Task<string?> CancelAsync(int deliveryId, string userId, string reason)
    {
        return ChangeStatusAsync(deliveryId, DeliveryStatus.Cancelled, userId, reason);
    }

    public Task<bool> IsPaidAsync(int deliveryId)
        => _db.Payments.AnyAsync(p =>
            p.DeliveryId == deliveryId
            && p.Status == PaymentStatus.Paid
            // A cancelled delivery is never "paid": the money is owed back, not earned.
            && p.Delivery!.Status != DeliveryStatus.Cancelled);

    public List<DeliveryStatus> GetAllowedNextStatuses(DeliveryStatus current)
    {
        // Assigned is hidden: it is only reached through the Assign page.
        return AllowedTransitions[current].Where(s => s != DeliveryStatus.Assigned).ToList();
    }

    // ---------- helpers ----------

    private void AddHistory(Delivery delivery, DeliveryStatus newStatus, string userId, DateTime when, string? notes)
    {
        _db.DeliveryStatusHistories.Add(new DeliveryStatusHistory
        {
            DeliveryId = delivery.DeliveryId,
            PreviousStatus = delivery.Status,
            NewStatus = newStatus,
            ChangedAt = when,
            ChangedByUserId = userId,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
        });
    }

    /// <summary>
    /// Assignments that overlap this delivery in time. Each delivery is compared using its own
    /// DurationHours, so a 2-hour job no longer blocks (or frees) a 4-hour window.
    /// </summary>
    private async Task<List<DeliveryAssignment>> OverlappingAssignments(Delivery delivery)
    {
        var start = delivery.ScheduledDate;
        var end = start.AddHours((double)delivery.DurationHours);

        var active = await _db.DeliveryAssignments.AsNoTracking()
            .Include(a => a.Delivery)
            .Where(a => a.DeliveryId != delivery.DeliveryId
                     && (a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress))
            .ToListAsync();

        return active.Where(a =>
        {
            var other = a.Delivery!;
            var otherStart = other.ScheduledDate;
            var otherEnd = otherStart.AddHours((double)other.DurationHours);
            return otherStart < end && otherEnd > start;
        }).ToList();
    }

    private async Task<List<int>> BusyVehicleIdsAsync(Delivery delivery)
    {
        return (await OverlappingAssignments(delivery)).Select(a => a.VehicleId).Distinct().ToList();
    }

    private async Task<List<int>> BusyDriverIdsAsync(Delivery delivery)
    {
        return (await OverlappingAssignments(delivery)).Select(a => a.DriverId).Distinct().ToList();
    }
}
