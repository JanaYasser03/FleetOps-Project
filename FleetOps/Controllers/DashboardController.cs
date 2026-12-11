using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Recommendation;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.StaffRoles)]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly IRecommendationService _recommendations;

    public DashboardController(
        ApplicationDbContext db,
        IRecommendationService recommendations)
    {
        _db = db;
        _recommendations = recommendations;
    }

    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(FleetRoles.Customer))
            return RedirectToAction("Index", "CustomerPortal");

        if (User.IsInRole(FleetRoles.Driver))
            return RedirectToAction("Index", "DriverPortal");

        var isAdmin = User.IsInRole(FleetRoles.Admin);
        var isFleetManager = !isAdmin && User.IsInRole(FleetRoles.FleetManager);
        var isDispatcher = !isAdmin && !isFleetManager && User.IsInRole(FleetRoles.Dispatcher);

        var roleLabel = isAdmin
            ? "Admin Overview"
            : isFleetManager
                ? "Fleet Manager Overview"
                : "Dispatcher Overview";

        var today = FleetRules.Today;
        var nextWeek = today.AddDays(7);

        var totalDeliveries = await _db.Deliveries.CountAsync();
        var pendingDeliveries = await _db.Deliveries.CountAsync(d => d.Status == DeliveryStatus.Pending);
        var activeDeliveries = await _db.Deliveries.CountAsync(d =>
            d.Status == DeliveryStatus.Assigned || d.Status == DeliveryStatus.InTransit);
        var deliveredCount = await _db.Deliveries.CountAsync(d => d.Status == DeliveryStatus.Delivered);
        var completionRate = totalDeliveries == 0
            ? 0
            : (int)Math.Round(deliveredCount * 100.0 / totalDeliveries);

        var model = new StaffOverviewViewModel
        {
            IsAdmin = isAdmin,
            IsFleetManager = isFleetManager,
            IsDispatcher = isDispatcher,
            RoleLabel = roleLabel,
            TotalDeliveries = totalDeliveries,
            PendingDeliveries = pendingDeliveries,
            ActiveDeliveries = activeDeliveries,
            DeliveredDeliveries = deliveredCount,
            CompletionRatePercent = completionRate,
            OpenComplaintsCount = await _db.DriverComplaints.CountAsync(c =>
                c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.InReview),
            UnassignedPendingCount = pendingDeliveries
        };

        // Who is on a delivery right now: those resources are not available.
        var busyVehicleIds = await _db.DeliveryAssignments
            .Where(a => a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress)
            .Select(a => a.VehicleId)
            .Distinct()
            .ToListAsync();

        var busyDriverIds = await _db.DeliveryAssignments
            .Where(a => a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress)
            .Select(a => a.DriverId)
            .Distinct()
            .ToListAsync();

        var now = DateTime.Now;

        model.AssignedDeliveries = await _db.Deliveries.CountAsync(d => d.Status == DeliveryStatus.Assigned);
        model.InTransitDeliveries = await _db.Deliveries.CountAsync(d => d.Status == DeliveryStatus.InTransit);
        model.FailedDeliveries = await _db.Deliveries.CountAsync(d => d.Status == DeliveryStatus.Failed);
        model.DelayedDeliveries = await _db.Deliveries.CountAsync(d =>
            d.Status != DeliveryStatus.Delivered &&
            d.Status != DeliveryStatus.Cancelled &&
            d.Status != DeliveryStatus.Failed &&
            d.ScheduledDate < now);
        model.TodayDeliveries = await _db.Deliveries.CountAsync(d =>
            d.ScheduledDate >= DateTime.Today && d.ScheduledDate < DateTime.Today.AddDays(1));
        model.AvailableDriversCount = await _db.Drivers.CountAsync(d =>
            d.EmploymentStatus == EmploymentStatus.Active &&
            d.LicenseExpiryDate >= today &&
            !busyDriverIds.Contains(d.DriverId));

        if (isAdmin)
        {
            model.TotalUsers = await _db.Users.CountAsync();
            model.ActiveUsers = await _db.Users.CountAsync(u => u.IsActive);
        }

        // Fleet headcounts feed both the dispatcher tiles and the fleet manager tiles.
        model.TotalVehicles = await _db.Vehicles.CountAsync();
        model.TotalDrivers = await _db.Drivers.CountAsync();
        model.ActiveDrivers = await _db.Drivers.CountAsync(d => d.EmploymentStatus == EmploymentStatus.Active);
        model.AvailableVehicles = await _db.Vehicles.CountAsync(v =>
            v.Status == VehicleStatus.Available && !busyVehicleIds.Contains(v.VehicleId));

        if (isAdmin || isFleetManager)
        {
            model.OverdueMaintenanceCount = await _db.MaintenanceRecords.CountAsync(m =>
                (m.Status == MaintenanceStatus.Scheduled || m.Status == MaintenanceStatus.InProgress) &&
                m.ScheduledDate < today);

            var in30Days = today.AddDays(30);

            // A vehicle is in use while it is on an active delivery; the status enum alone
            // stays Available because assigning does not rewrite the vehicle status.
            model.VehiclesInUse = busyVehicleIds.Count;
            model.VehiclesUnderMaintenance = await _db.Vehicles.CountAsync(v => v.Status == VehicleStatus.UnderMaintenance);
            model.VehiclesOutOfService = await _db.Vehicles.CountAsync(v => v.Status == VehicleStatus.OutOfService);

            model.DocumentsExpiringSoon = await _db.VehicleDocuments.CountAsync(d =>
                d.ExpiryDate >= today && d.ExpiryDate <= in30Days);
            model.DocumentsExpired = await _db.VehicleDocuments.CountAsync(d => d.ExpiryDate < today);

            model.FuelCostTotal = await _db.FuelRecords.SumAsync(f => (decimal?)f.Cost) ?? 0m;
            model.MaintenanceCostTotal = await _db.MaintenanceRecords.SumAsync(m => (decimal?)m.Cost) ?? 0m;
            model.UtilizationPercent = model.TotalVehicles == 0
                ? 0
                : (int)Math.Round(model.VehiclesInUse * 100.0 / model.TotalVehicles);

            model.MaintenanceDueNext7Days = await _db.MaintenanceRecords.CountAsync(m =>
                (m.Status == MaintenanceStatus.Scheduled || m.Status == MaintenanceStatus.InProgress) &&
                m.ScheduledDate <= nextWeek);

            var monthStart = new DateTime(today.Year, today.Month, 1);

            model.MonthlyCostTotal = await _db.Expenses
                .Where(e => e.ExpenseDate >= monthStart && e.ExpenseDate < monthStart.AddMonths(1))
                .SumAsync(e => (decimal?)e.Amount) ?? 0m;
        }

        // Last 7 days delivery activity
        var startDate = DateTime.Today.AddDays(-6);
        var endDate = DateTime.Today.AddDays(1);

        var windowDeliveries = await _db.Deliveries
            .AsNoTracking()
            .Where(d =>
                (d.ScheduledDate >= startDate && d.ScheduledDate < endDate) ||
                (d.DeliveredAt != null && d.DeliveredAt >= startDate && d.DeliveredAt < endDate))
            .Select(d => new { d.Status, d.ScheduledDate, d.DeliveredAt })
            .ToListAsync();

        var rawBars = new List<(string Label, bool IsToday, int Delivered, int InProgress)>();
        for (var i = 0; i < 7; i++)
        {
            var day = startDate.AddDays(i);
            var nextDay = day.AddDays(1);

            var dayDelivered = windowDeliveries.Count(d =>
                d.Status == DeliveryStatus.Delivered &&
                (d.DeliveredAt ?? d.ScheduledDate) >= day &&
                (d.DeliveredAt ?? d.ScheduledDate) < nextDay);

            var dayInProgress = windowDeliveries.Count(d =>
                (d.Status == DeliveryStatus.Assigned || d.Status == DeliveryStatus.InTransit) &&
                d.ScheduledDate >= day &&
                d.ScheduledDate < nextDay);

            rawBars.Add((day.ToString("ddd"), day == DateTime.Today, dayDelivered, dayInProgress));
        }

        var maxDayTotal = rawBars.Max(b => b.Delivered + b.InProgress);
        var chartMax = maxDayTotal <= 4 ? 4 : ((maxDayTotal + 3) / 4) * 4;

        model.ChartMaxCount = chartMax;
        model.WeeklyOrdersTotal = rawBars.Sum(b => b.Delivered + b.InProgress);
        model.DailyBars = rawBars.Select(b => new DailyDeliveryBar
        {
            DayLabel = b.Label,
            IsToday = b.IsToday,
            DeliveredCount = b.Delivered,
            InProgressCount = b.InProgress,
            DeliveredPercent = (int)Math.Round(b.Delivered * 100.0 / chartMax),
            InProgressPercent = (int)Math.Round(b.InProgress * 100.0 / chartMax)
        }).ToList();

        // Latest 5 deliveries
        var recent = await _db.Deliveries
            .AsNoTracking()
            .Include(d => d.Customer)
            .Include(d => d.Assignments)
                .ThenInclude(a => a.Driver)
            .Include(d => d.Assignments)
                .ThenInclude(a => a.Vehicle)
            .OrderByDescending(d => d.ScheduledDate)
            .Take(5)
            .ToListAsync();

        model.RecentDeliveries = recent.Select(d =>
        {
            var latestAssignment = d.Assignments
                .Where(a => a.Status != AssignmentStatus.Cancelled)
                .OrderByDescending(a => a.AssignedAt)
                .FirstOrDefault();

            return new RecentDeliveryRow
            {
                DeliveryId = d.DeliveryId,
                ScheduledDate = d.ScheduledDate,
                CustomerName = d.Customer?.FullName ?? "Unknown customer",
                DeliveryAddress = d.DeliveryAddress,
                DriverName = latestAssignment?.Driver?.FullName,
                VehiclePlate = latestAssignment?.Vehicle?.PlateNumber,
                Status = d.Status
            };
        }).ToList();

        // Real recommendation for next pending delivery
        var nextPending = await _db.Deliveries
            .AsNoTracking()
            .Include(d => d.Customer)
            .Where(d => d.Status == DeliveryStatus.Pending)
            .OrderByDescending(d => d.Priority)
            .ThenBy(d => d.ScheduledDate)
            .FirstOrDefaultAsync();

        if (nextPending != null)
        {
            model.NextPendingDelivery = nextPending;
            var rec = await _recommendations.GetRecommendationsAsync(nextPending.DeliveryId);
            model.TopRecommendations = rec.Vehicles.Take(2).ToList();
        }

        return View(model);
    }
}
