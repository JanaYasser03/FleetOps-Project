using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/dashboard")]
[Produces("application/json")]
[Authorize(Roles = FleetRoles.StaffRoles)]
public class DashboardApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    public DashboardApiController(ApplicationDbContext db) => _db = db;

    [HttpGet("summary")]
    [ProducesResponseType(typeof(DashboardSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardSummaryResponse>> Summary()
    {
        var total = await _db.Deliveries.CountAsync();
        var delivered = await _db.Deliveries.CountAsync(d => d.Status == DeliveryStatus.Delivered);

        var today = FleetRules.Today;
        var nextWeek = today.AddDays(7);

        return new DashboardSummaryResponse
        {
            TotalDeliveries = total,
            PendingDeliveries = await _db.Deliveries.CountAsync(d => d.Status == DeliveryStatus.Pending),
            ActiveDeliveries = await _db.Deliveries.CountAsync(d =>
                d.Status == DeliveryStatus.Assigned || d.Status == DeliveryStatus.InTransit),
            DeliveredDeliveries = delivered,
            CompletionRatePercent = total == 0 ? 0 : (int)Math.Round(delivered * 100.0 / total),
            OpenComplaints = await _db.DriverComplaints.CountAsync(c =>
                c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.InReview),
            TotalCustomers = await _db.Customers.CountAsync(),
            TotalVehicles = await _db.Vehicles.CountAsync(),
            AvailableVehicles = await _db.Vehicles.CountAsync(v => v.Status == VehicleStatus.Available),
            TotalDrivers = await _db.Drivers.CountAsync(),
            ActiveDrivers = await _db.Drivers.CountAsync(d => d.EmploymentStatus == EmploymentStatus.Active),
            MaintenanceDueNext7Days = await _db.MaintenanceRecords.CountAsync(m =>
                (m.Status == MaintenanceStatus.Scheduled || m.Status == MaintenanceStatus.InProgress) &&
                m.ScheduledDate <= nextWeek),
            OverdueMaintenance = await _db.MaintenanceRecords.CountAsync(m =>
                (m.Status == MaintenanceStatus.Scheduled || m.Status == MaintenanceStatus.InProgress) &&
                m.ScheduledDate < today)
        };
    }

    [HttpGet("activity")]
    [ProducesResponseType(typeof(List<DeliveryActivityResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DeliveryActivityResponse>>> Activity()
    {
        var startDate = DateTime.Today.AddDays(-6);
        var endDate = DateTime.Today.AddDays(1);

        var window = await _db.Deliveries.AsNoTracking()
            .Where(d =>
                (d.ScheduledDate >= startDate && d.ScheduledDate < endDate) ||
                (d.DeliveredAt != null && d.DeliveredAt >= startDate && d.DeliveredAt < endDate))
            .Select(d => new { d.Status, d.ScheduledDate, d.DeliveredAt })
            .ToListAsync();

        var days = new List<DeliveryActivityResponse>();
        for (var i = 0; i < 7; i++)
        {
            var day = startDate.AddDays(i);
            var nextDay = day.AddDays(1);

            days.Add(new DeliveryActivityResponse
            {
                Date = day,
                DayLabel = day.ToString("ddd"),
                DeliveredCount = window.Count(d =>
                    d.Status == DeliveryStatus.Delivered &&
                    (d.DeliveredAt ?? d.ScheduledDate) >= day &&
                    (d.DeliveredAt ?? d.ScheduledDate) < nextDay),
                InProgressCount = window.Count(d =>
                    (d.Status == DeliveryStatus.Assigned || d.Status == DeliveryStatus.InTransit) &&
                    d.ScheduledDate >= day &&
                    d.ScheduledDate < nextDay)
            });
        }

        return days;
    }

    [HttpGet("recent-deliveries")]
    [ProducesResponseType(typeof(List<DashboardRecentDeliveryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DashboardRecentDeliveryResponse>>> RecentDeliveries(int take = 5)
    {
        var deliveries = await _db.Deliveries.AsNoTracking()
            .Include(d => d.Customer)
            .Include(d => d.Assignments).ThenInclude(a => a.Driver)
            .Include(d => d.Assignments).ThenInclude(a => a.Vehicle)
            .OrderByDescending(d => d.ScheduledDate)
            .Take(take < 1 ? 5 : take)
            .ToListAsync();

        return deliveries.Select(d =>
        {
            var assignment = d.Assignments
                .Where(a => a.Status != AssignmentStatus.Cancelled)
                .OrderByDescending(a => a.AssignedAt)
                .FirstOrDefault();

            return new DashboardRecentDeliveryResponse
            {
                DeliveryId = d.DeliveryId,
                CustomerName = d.Customer?.FullName,
                DeliveryAddress = d.DeliveryAddress,
                ScheduledDate = d.ScheduledDate,
                Status = d.Status,
                DriverName = assignment?.Driver?.FullName,
                VehiclePlate = assignment?.Vehicle?.PlateNumber
            };
        }).ToList();
    }
}

public class DashboardSummaryResponse
{
    public int TotalDeliveries { get; set; }
    public int PendingDeliveries { get; set; }
    public int ActiveDeliveries { get; set; }
    public int DeliveredDeliveries { get; set; }
    public int CompletionRatePercent { get; set; }
    public int OpenComplaints { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalVehicles { get; set; }
    public int AvailableVehicles { get; set; }
    public int TotalDrivers { get; set; }
    public int ActiveDrivers { get; set; }
    public int MaintenanceDueNext7Days { get; set; }
    public int OverdueMaintenance { get; set; }
}

public class DeliveryActivityResponse
{
    public DateTime Date { get; set; }
    public string DayLabel { get; set; } = string.Empty;
    public int DeliveredCount { get; set; }
    public int InProgressCount { get; set; }
}

public class DashboardRecentDeliveryResponse
{
    public int DeliveryId { get; set; }
    public string? CustomerName { get; set; }
    public string DeliveryAddress { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public DeliveryStatus Status { get; set; }
    public string? DriverName { get; set; }
    public string? VehiclePlate { get; set; }
}
