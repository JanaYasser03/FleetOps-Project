using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers.Api;

/// <summary>Fleet management analytics and cost reports.</summary>
[ApiController]
[Route("api/reports")]
[Produces("application/json")]
[Authorize(Roles = FleetRoles.Admin + "," + FleetRoles.FleetManager)]
public class ReportsApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;

    public ReportsApiController(ApplicationDbContext db) => _db = db;

    /// <summary>Fleet utilization, driver performance, fuel, maintenance and expense report for a date range.</summary>
    [HttpGet("fleet")]
    [ProducesResponseType(typeof(FleetReportApiResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<FleetReportApiResponse>> Fleet(DateOnly? from, DateOnly? to, int? vehicleId)
    {
        var today = FleetRules.Today;
        var start = from ?? today.AddDays(-29);
        var end = to ?? today;
        if (end < start) (start, end) = (end, start);

        var startDt = start.ToDateTime(TimeOnly.MinValue);
        var endDt = end.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var daysInRange = end.DayNumber - start.DayNumber + 1;

        var vehicles = await _db.Vehicles.AsNoTracking().OrderBy(v => v.PlateNumber).ToListAsync();
        var busyVehicleIds = await _db.DeliveryAssignments.AsNoTracking()
            .Where(a => a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress)
            .Select(a => a.VehicleId)
            .Distinct()
            .ToListAsync();

        var drivers = await _db.Drivers.AsNoTracking().OrderBy(d => d.FullName).ToListAsync();
        var busyDriverIds = await _db.DeliveryAssignments.AsNoTracking()
            .Where(a => a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress)
            .Select(a => a.DriverId)
            .Distinct()
            .ToListAsync();

        var in30Days = today.AddDays(FleetRules.ExpiryWarningDays);

        var deliveries = await _db.Deliveries.AsNoTracking()
            .Include(d => d.Assignments)
            .Where(d => d.ScheduledDate >= startDt && d.ScheduledDate < endDt)
            .ToListAsync();

        var fuelQuery = _db.FuelRecords.AsNoTracking()
            .Include(f => f.Vehicle)
            .Where(f => f.FuelDate >= startDt && f.FuelDate < endDt);

        var maintenanceQuery = _db.MaintenanceRecords.AsNoTracking()
            .Where(m => m.ScheduledDate >= start && m.ScheduledDate <= end);

        var expenseQuery = _db.Expenses.AsNoTracking()
            .Where(e => e.ExpenseDate >= startDt && e.ExpenseDate < endDt);

        if (vehicleId.HasValue && vehicleId.Value > 0)
        {
            deliveries = deliveries.Where(d => d.Assignments.Any(a => a.VehicleId == vehicleId.Value)).ToList();
            fuelQuery = fuelQuery.Where(f => f.VehicleID == vehicleId.Value);
            maintenanceQuery = maintenanceQuery.Where(m => m.VehicleId == vehicleId.Value);
            expenseQuery = expenseQuery.Where(e => e.VehicleID == vehicleId.Value);
        }

        var fuel = await fuelQuery.ToListAsync();
        var maintenance = await maintenanceQuery.ToListAsync();
        var expenses = await expenseQuery.ToListAsync();

        var vehicleScope = vehicleId.HasValue && vehicleId.Value > 0
            ? vehicles.Where(v => v.VehicleId == vehicleId.Value).ToList()
            : vehicles;

        var utilization = vehicleScope.Select(v =>
        {
            var vd = deliveries.Where(d => d.Assignments.Any(a => a.VehicleId == v.VehicleId)).ToList();
            var daysUsed = vd.Select(d => d.ScheduledDate.Date).Distinct().Count();
            return new VehicleUtilizationRow
            {
                PlateNumber = v.PlateNumber,
                VehicleName = $"{v.Make} {v.Model}",
                Status = v.Status,
                Deliveries = vd.Count,
                Completed = vd.Count(d => d.Status == DeliveryStatus.Delivered),
                DaysUsed = daysUsed,
                UtilizationPercent = daysInRange == 0 ? 0 : (int)Math.Round(daysUsed * 100.0 / daysInRange),
                FuelCost = fuel.Where(f => f.VehicleID == v.VehicleId).Sum(f => f.Cost),
                MaintenanceCost = maintenance.Where(m => m.VehicleId == v.VehicleId).Sum(m => m.Cost)
            };
        })
        .OrderByDescending(r => r.UtilizationPercent)
        .ThenBy(r => r.PlateNumber)
        .ToList();

        var openComplaints = await _db.DriverComplaints.AsNoTracking()
            .Where(c => c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.InReview)
            .GroupBy(c => c.DriverId)
            .Select(g => new { DriverId = g.Key, Count = g.Count() })
            .ToListAsync();

        var driverPerformance = drivers.Select(d =>
        {
            var dd = deliveries.Where(del => del.Assignments.Any(a => a.DriverId == d.DriverId && a.Status != AssignmentStatus.Cancelled)).ToList();
            var completed = dd.Where(del => del.Status == DeliveryStatus.Delivered).ToList();
            return new DriverPerformanceRow
            {
                FullName = d.FullName,
                EmploymentStatus = d.EmploymentStatus,
                LicenseExpiryDate = d.LicenseExpiryDate,
                LicenseExpired = d.IsLicenseExpired,
                Assigned = dd.Count,
                Completed = completed.Count,
                Failed = dd.Count(del => del.Status == DeliveryStatus.Failed),
                OnTime = completed.Count(del => del.DeliveredAt != null && del.DeliveredAt <= del.ScheduledDate),
                OpenComplaints = openComplaints.FirstOrDefault(c => c.DriverId == d.DriverId)?.Count ?? 0
            };
        })
        .OrderByDescending(r => r.Completed)
        .ThenBy(r => r.FullName)
        .ToList();

        var fuelCost = fuel.Sum(f => f.Cost);
        var maintenanceCost = maintenance.Where(m => m.Status != MaintenanceStatus.Cancelled).Sum(m => m.Cost);
        var otherExpenseCost = expenses.Sum(e => e.Amount);

        return new FleetReportApiResponse
        {
            From = start,
            To = end,
            VehicleId = vehicleId,
            DaysInRange = daysInRange,
            TotalVehicles = vehicles.Count,
            AvailableVehicles = vehicles.Count(v => v.Status == VehicleStatus.Available),
            AssignedVehicles = vehicles.Count(v => busyVehicleIds.Contains(v.VehicleId)),
            UnderMaintenanceVehicles = vehicles.Count(v => v.Status == VehicleStatus.UnderMaintenance),
            OutOfServiceVehicles = vehicles.Count(v => v.Status == VehicleStatus.OutOfService),
            TotalDrivers = drivers.Count,
            ActiveDrivers = drivers.Count(d => d.EmploymentStatus == EmploymentStatus.Active),
            AvailableDriversNow = drivers.Count(d => d.EmploymentStatus == EmploymentStatus.Active && !d.IsLicenseExpired && !busyDriverIds.Contains(d.DriverId)),
            DocumentsExpiringSoon = await _db.VehicleDocuments.AsNoTracking().CountAsync(d => d.ExpiryDate >= today && d.ExpiryDate <= in30Days),
            DocumentsExpired = await _db.VehicleDocuments.AsNoTracking().CountAsync(d => d.ExpiryDate < today),
            FleetUtilizationPercent = utilization.Count == 0 ? 0 : (int)Math.Round(utilization.Average(r => r.UtilizationPercent)),
            Utilization = utilization,
            DriverPerformance = driverPerformance,
            FuelLitres = fuel.Sum(f => f.Quantity),
            FuelCost = fuelCost,
            Fuel = fuel.GroupBy(f => f.VehicleID).Select(g => new FuelRow
            {
                PlateNumber = g.First().Vehicle?.PlateNumber ?? $"#{g.Key}",
                Refuels = g.Count(),
                Litres = g.Sum(f => f.Quantity),
                Cost = g.Sum(f => f.Cost)
            }).OrderByDescending(r => r.Cost).ToList(),
            MaintenanceJobs = maintenance.Count(m => m.Status != MaintenanceStatus.Cancelled),
            MaintenanceCost = maintenanceCost,
            MaintenanceByType = maintenance.Where(m => m.Status != MaintenanceStatus.Cancelled)
                .GroupBy(m => m.MaintenanceType)
                .Select(g => new MaintenanceTypeRow { Type = g.Key, Jobs = g.Count(), Cost = g.Sum(m => m.Cost) })
                .OrderByDescending(r => r.Cost).ToList(),
            OtherExpenseCost = otherExpenseCost,
            GrandTotal = fuelCost + maintenanceCost + otherExpenseCost
        };
    }
}

public class FleetReportApiResponse
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public int? VehicleId { get; set; }
    public int DaysInRange { get; set; }
    public int TotalVehicles { get; set; }
    public int AvailableVehicles { get; set; }
    public int AssignedVehicles { get; set; }
    public int UnderMaintenanceVehicles { get; set; }
    public int OutOfServiceVehicles { get; set; }
    public int TotalDrivers { get; set; }
    public int ActiveDrivers { get; set; }
    public int AvailableDriversNow { get; set; }
    public int DocumentsExpiringSoon { get; set; }
    public int DocumentsExpired { get; set; }
    public int FleetUtilizationPercent { get; set; }
    public List<VehicleUtilizationRow> Utilization { get; set; } = new();
    public List<DriverPerformanceRow> DriverPerformance { get; set; } = new();
    public decimal FuelLitres { get; set; }
    public decimal FuelCost { get; set; }
    public List<FuelRow> Fuel { get; set; } = new();
    public int MaintenanceJobs { get; set; }
    public decimal MaintenanceCost { get; set; }
    public List<MaintenanceTypeRow> MaintenanceByType { get; set; } = new();
    public decimal OtherExpenseCost { get; set; }
    public decimal GrandTotal { get; set; }
}
