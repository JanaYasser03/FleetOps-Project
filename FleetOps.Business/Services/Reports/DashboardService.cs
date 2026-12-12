using FleetOps.Data;
using FleetOps.Models;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Reports;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _db;
    public DashboardService(ApplicationDbContext db) => _db = db;

    public async Task<DashboardSummaryData> GetSummaryAsync()
    {
        var total = await _db.Deliveries.CountAsync();
        var delivered = await _db.Deliveries.CountAsync(d => d.Status == DeliveryStatus.Delivered);

        var today = FleetRules.Today;
        var nextWeek = today.AddDays(7);

        return new DashboardSummaryData(
            TotalDeliveries: total,
            PendingDeliveries: await _db.Deliveries.CountAsync(d => d.Status == DeliveryStatus.Pending),
            ActiveDeliveries: await _db.Deliveries.CountAsync(d =>
                d.Status == DeliveryStatus.Assigned || d.Status == DeliveryStatus.InTransit),
            DeliveredDeliveries: delivered,
            CompletionRatePercent: total == 0 ? 0 : (int)Math.Round(delivered * 100.0 / total),
            OpenComplaints: await _db.DriverComplaints.CountAsync(c =>
                c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.InReview),
            TotalCustomers: await _db.Customers.CountAsync(),
            TotalVehicles: await _db.Vehicles.CountAsync(),
            AvailableVehicles: await _db.Vehicles.CountAsync(v => v.Status == VehicleStatus.Available),
            TotalDrivers: await _db.Drivers.CountAsync(),
            ActiveDrivers: await _db.Drivers.CountAsync(d => d.EmploymentStatus == EmploymentStatus.Active),
            MaintenanceDueNext7Days: await _db.MaintenanceRecords.CountAsync(m =>
                (m.Status == MaintenanceStatus.Scheduled || m.Status == MaintenanceStatus.InProgress) &&
                m.ScheduledDate <= nextWeek),
            OverdueMaintenance: await _db.MaintenanceRecords.CountAsync(m =>
                (m.Status == MaintenanceStatus.Scheduled || m.Status == MaintenanceStatus.InProgress) &&
                m.ScheduledDate < today));
    }

    public async Task<List<DeliveryActivityData>> GetActivityAsync()
    {
        var startDate = DateTime.Today.AddDays(-6);
        var endDate = DateTime.Today.AddDays(1);

        var window = await _db.Deliveries.AsNoTracking()
            .Where(d =>
                (d.ScheduledDate >= startDate && d.ScheduledDate < endDate) ||
                (d.DeliveredAt != null && d.DeliveredAt >= startDate && d.DeliveredAt < endDate))
            .Select(d => new { d.Status, d.ScheduledDate, d.DeliveredAt })
            .ToListAsync();

        var days = new List<DeliveryActivityData>();
        for (var i = 0; i < 7; i++)
        {
            var day = startDate.AddDays(i);
            var nextDay = day.AddDays(1);

            days.Add(new DeliveryActivityData(
                Date: day,
                DayLabel: day.ToString("ddd"),
                DeliveredCount: window.Count(d =>
                    d.Status == DeliveryStatus.Delivered &&
                    (d.DeliveredAt ?? d.ScheduledDate) >= day &&
                    (d.DeliveredAt ?? d.ScheduledDate) < nextDay),
                InProgressCount: window.Count(d =>
                    (d.Status == DeliveryStatus.Assigned || d.Status == DeliveryStatus.InTransit) &&
                    d.ScheduledDate >= day &&
                    d.ScheduledDate < nextDay)));
        }

        return days;
    }

    public async Task<List<Delivery>> GetRecentDeliveriesAsync(int take)
    {
        return await _db.Deliveries.AsNoTracking()
            .Include(d => d.Customer)
            .Include(d => d.Assignments).ThenInclude(a => a.Driver)
            .Include(d => d.Assignments).ThenInclude(a => a.Vehicle)
            .OrderByDescending(d => d.ScheduledDate)
            .Take(take < 1 ? 5 : take)
            .ToListAsync();
    }
}
