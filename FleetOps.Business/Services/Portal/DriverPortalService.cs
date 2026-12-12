using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Services.Deliveries;
using FleetOps.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Portal;

public interface IDriverPortalService
{
    Task<Driver?> GetDriverAsync(string userId);
    Task<DriverDashboardViewModel> GetDashboardAsync(Driver driver);
    Task<List<DeliveryAssignment>> GetMyDeliveriesAsync(int driverId);
    Task<List<DriverShift>> GetMyShiftsAsync(int driverId);

    /// <summary>Start / deliver / fail one of the driver's own deliveries. Returns null on success, otherwise the error text.</summary>
    Task<string?> UpdateStatusAsync(Driver driver, int deliveryId, DeliveryStatus target, string userId, string? reason);

    Task<List<Vehicle>> GetVehiclesAsync();
    Task<int?> GetCurrentVehicleIdAsync(int driverId);
    Task<string?> SubmitComplaintAsync(Driver driver, DriverComplaintViewModel model);
    Task<List<DriverComplaint>> GetMyComplaintsAsync(int driverId);
}

public class DriverPortalService : IDriverPortalService
{
    private readonly ApplicationDbContext _db;
    private readonly IDeliveryService _deliveries;

    public DriverPortalService(ApplicationDbContext db, IDeliveryService deliveries)
    {
        _db = db;
        _deliveries = deliveries;
    }

    public Task<Driver?> GetDriverAsync(string userId)
        => _db.Drivers.AsNoTracking().FirstOrDefaultAsync(d => d.ApplicationUserId == userId);

    private IQueryable<DeliveryAssignment> WithDetails(IQueryable<DeliveryAssignment> q) => q
        .Include(a => a.Delivery).ThenInclude(d => d!.Customer)
        .Include(a => a.Delivery).ThenInclude(d => d!.Items)
        .Include(a => a.Vehicle)
        .AsSplitQuery();

    public async Task<DriverDashboardViewModel> GetDashboardAsync(Driver driver)
    {
        var today = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var mine = _db.DeliveryAssignments.AsNoTracking().Where(a => a.DriverId == driver.DriverId);

        // Today's deliveries. A failed delivery keeps a cancelled assignment, so it is shown too;
        // deliveries that were un-assigned or cancelled by the office are not.
        var todayRows = await WithDetails(mine.Where(a =>
                a.Delivery!.ScheduledDate >= today && a.Delivery.ScheduledDate < tomorrow
                && (a.Status != AssignmentStatus.Cancelled || a.Delivery.Status == DeliveryStatus.Failed)))
            .ToListAsync();

        var todayList = todayRows
            .GroupBy(a => a.DeliveryId)
            .Select(g => g.OrderByDescending(a => a.AssignedAt).First())
            .OrderBy(a => a.Delivery!.ScheduledDate)
            .ToList();

        // Current: a delivery already on the road (any day), otherwise the next assigned one today.
        var inTransit = await WithDetails(mine.Where(a =>
                a.Status == AssignmentStatus.InProgress && a.Delivery!.Status == DeliveryStatus.InTransit))
            .OrderBy(a => a.Delivery!.ScheduledDate)
            .FirstOrDefaultAsync();

        var current = inTransit ?? todayList.FirstOrDefault(a =>
            a.Status == AssignmentStatus.Assigned && a.Delivery!.Status == DeliveryStatus.Assigned);

        var shifts = await _db.DriverShifts.AsNoTracking()
            .Where(s => s.DriverId == driver.DriverId && s.EndTime >= today && s.Status != ShiftStatus.Cancelled)
            .OrderBy(s => s.StartTime).Take(6).ToListAsync();

        var history = await mine
            .Where(a => a.Status == AssignmentStatus.Completed && a.Delivery!.Status == DeliveryStatus.Delivered)
            .Include(a => a.Delivery).ThenInclude(d => d!.Customer)
            .OrderByDescending(a => a.CompletedAt).Take(10)
            .ToListAsync();

        var vehicle = current?.Vehicle
            ?? todayList.FirstOrDefault(a => a.Delivery!.Status != DeliveryStatus.Failed)?.Vehicle;

        return new DriverDashboardViewModel
        {
            Driver = driver,
            Today = today,
            TodayCount = todayList.Count,
            CompletedToday = todayList.Count(a => a.Delivery!.Status == DeliveryStatus.Delivered),
            Remaining = todayList.Count(a => a.Delivery!.Status == DeliveryStatus.Assigned
                                          || a.Delivery.Status == DeliveryStatus.InTransit),
            TodayShift = shifts.FirstOrDefault(s => s.StartTime < tomorrow),
            Current = current,
            TodayList = todayList,
            Vehicle = vehicle,
            Shifts = shifts,
            History = history,
            LicenseDaysLeft = driver.LicenseExpiryDate.DayNumber - DateOnly.FromDateTime(today).DayNumber
        };
    }

    public async Task<List<DeliveryAssignment>> GetMyDeliveriesAsync(int driverId)
    {
        var rows = await WithDetails(_db.DeliveryAssignments.AsNoTracking().Where(a =>
                a.DriverId == driverId
                && (a.Status != AssignmentStatus.Cancelled || a.Delivery!.Status == DeliveryStatus.Failed)))
            .OrderByDescending(a => a.Delivery!.ScheduledDate)
            .Take(100)
            .ToListAsync();

        return rows.GroupBy(a => a.DeliveryId)
            .Select(g => g.OrderByDescending(a => a.AssignedAt).First())
            .OrderByDescending(a => a.Delivery!.ScheduledDate)
            .ToList();
    }

    public Task<List<DriverShift>> GetMyShiftsAsync(int driverId)
        => _db.DriverShifts.AsNoTracking()
            .Where(s => s.DriverId == driverId && s.EndTime >= DateTime.Today.AddDays(-7))
            .OrderBy(s => s.StartTime)
            .ToListAsync();

    public async Task<string?> UpdateStatusAsync(Driver driver, int deliveryId, DeliveryStatus target, string userId, string? reason)
    {
        if (target != DeliveryStatus.InTransit && target != DeliveryStatus.Delivered && target != DeliveryStatus.Failed)
            return "Drivers can only start, deliver or fail a delivery.";

        var assignment = await _db.DeliveryAssignments.AsNoTracking()
            .Include(a => a.Delivery)
            .FirstOrDefaultAsync(a => a.DriverId == driver.DriverId && a.DeliveryId == deliveryId
                && (a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress));

        if (assignment?.Delivery == null) return "This delivery is not assigned to you.";

        if (target == DeliveryStatus.InTransit)
        {
            if (driver.EmploymentStatus != EmploymentStatus.Active)
                return "Only active drivers can start a delivery.";
            if (driver.IsLicenseExpired)
                return "Your licence has expired. Please contact the office before starting a delivery.";
        }

        if (target == DeliveryStatus.Failed && string.IsNullOrWhiteSpace(reason))
            return "Please write why the delivery failed.";

        return await _deliveries.ChangeStatusAsync(deliveryId, target, userId, reason);
    }

    public Task<List<Vehicle>> GetVehiclesAsync()
        => _db.Vehicles.AsNoTracking().OrderBy(v => v.PlateNumber).ToListAsync();

    public async Task<int?> GetCurrentVehicleIdAsync(int driverId)
    {
        return await _db.DeliveryAssignments.AsNoTracking()
            .Where(a => a.DriverId == driverId
                && (a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress))
            .OrderBy(a => a.Delivery!.ScheduledDate)
            .Select(a => (int?)a.VehicleId)
            .FirstOrDefaultAsync();
    }

    public async Task<string?> SubmitComplaintAsync(Driver driver, DriverComplaintViewModel model)
    {
        if (model.VehicleId == null || !await _db.Vehicles.AnyAsync(v => v.VehicleId == model.VehicleId))
            return "Vehicle not found.";

        // A driver reports on the vehicles they have been given, not on any vehicle in the fleet.
        if (!await _db.DeliveryAssignments
                .AnyAsync(a => a.DriverId == driver.DriverId && a.VehicleId == model.VehicleId))
            return "That vehicle is not one of yours.";

        if (model.DeliveryId != null && !await _db.DeliveryAssignments
                .AnyAsync(a => a.DeliveryId == model.DeliveryId && a.DriverId == driver.DriverId))
            return "That delivery is not yours.";

        _db.DriverComplaints.Add(new DriverComplaint
        {
            DriverId = driver.DriverId,
            VehicleId = model.VehicleId.Value,
            DeliveryId = model.DeliveryId,
            IssueType = model.IssueType,
            Severity = model.Severity,
            Description = model.Description.Trim(),
            Status = ComplaintStatus.Open,
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        return null;
    }

    public Task<List<DriverComplaint>> GetMyComplaintsAsync(int driverId)
        => _db.DriverComplaints.AsNoTracking()
            .Include(c => c.Vehicle)
            .Where(c => c.DriverId == driverId)
            .OrderByDescending(c => c.CreatedAt).Take(10)
            .ToListAsync();
}
