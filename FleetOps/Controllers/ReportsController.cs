using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

// Fleet Manager reporting: utilization, driver performance, fuel consumption,
// maintenance cost, fleet expense and availability for a chosen date range.
// Dispatchers do not get this page; it is a fleet management report.
[Authorize(Roles = FleetRoles.Admin + "," + FleetRoles.FleetManager)]
public class ReportsController : Controller
{
    private readonly ApplicationDbContext _db;

    public ReportsController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int? vehicleId)
    {
        var today = FleetRules.Today;
        var start = from ?? today.AddDays(-29);
        var end = to ?? today;

        if (end < start)
        {
            (start, end) = (end, start);
        }

        var startDt = start.ToDateTime(TimeOnly.MinValue);
        var endDt = end.AddDays(1).ToDateTime(TimeOnly.MinValue);

        var model = new FleetReportViewModel
        {
            From = start,
            To = end,
            VehicleId = vehicleId,
            DaysInRange = end.DayNumber - start.DayNumber + 1
        };

        var vehicles = await _db.Vehicles.AsNoTracking().OrderBy(v => v.PlateNumber).ToListAsync();

        model.VehicleOptions = vehicles
            .Select(v => new SelectListItem($"{v.PlateNumber} · {v.Make} {v.Model}", v.VehicleId.ToString()))
            .ToList();

        // ---------- Availability (always fleet-wide) ----------
        model.TotalVehicles = vehicles.Count;
        model.AvailableVehicles = vehicles.Count(v => v.Status == VehicleStatus.Available);
        // In use = on an active delivery (assigning a delivery does not change the vehicle status).
        var busyVehicleIds = await _db.DeliveryAssignments.AsNoTracking()
            .Where(a => a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress)
            .Select(a => a.VehicleId)
            .Distinct()
            .ToListAsync();

        model.AssignedVehicles = vehicles.Count(v => busyVehicleIds.Contains(v.VehicleId));
        model.UnderMaintenanceVehicles = vehicles.Count(v => v.Status == VehicleStatus.UnderMaintenance);
        model.OutOfServiceVehicles = vehicles.Count(v => v.Status == VehicleStatus.OutOfService);

        var drivers = await _db.Drivers.AsNoTracking().OrderBy(d => d.FullName).ToListAsync();
        model.TotalDrivers = drivers.Count;
        model.ActiveDrivers = drivers.Count(d => d.EmploymentStatus == EmploymentStatus.Active);

        var busyDriverIds = await _db.DeliveryAssignments.AsNoTracking()
            .Where(a => a.Status == AssignmentStatus.Assigned || a.Status == AssignmentStatus.InProgress)
            .Select(a => a.DriverId)
            .Distinct()
            .ToListAsync();

        model.AvailableDriversNow = drivers.Count(d =>
            d.EmploymentStatus == EmploymentStatus.Active &&
            !d.IsLicenseExpired &&
            !busyDriverIds.Contains(d.DriverId));

        var in30Days = today.AddDays(FleetRules.ExpiryWarningDays);
        model.DocumentsExpiringSoon = await _db.VehicleDocuments.AsNoTracking()
            .CountAsync(d => d.ExpiryDate >= today && d.ExpiryDate <= in30Days);
        model.DocumentsExpired = await _db.VehicleDocuments.AsNoTracking()
            .CountAsync(d => d.ExpiryDate < today);

        // ---------- Deliveries in range ----------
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
            deliveries = deliveries
                .Where(d => d.Assignments.Any(a => a.VehicleId == vehicleId.Value))
                .ToList();
            fuelQuery = fuelQuery.Where(f => f.VehicleID == vehicleId.Value);
            maintenanceQuery = maintenanceQuery.Where(m => m.VehicleId == vehicleId.Value);
            expenseQuery = expenseQuery.Where(e => e.VehicleID == vehicleId.Value);
        }

        var fuel = await fuelQuery.ToListAsync();
        var maintenance = await maintenanceQuery.ToListAsync();
        var expenses = await expenseQuery.ToListAsync();

        // ---------- Vehicle utilization ----------
        var vehicleScope = vehicleId.HasValue && vehicleId.Value > 0
            ? vehicles.Where(v => v.VehicleId == vehicleId.Value).ToList()
            : vehicles;

        foreach (var vehicle in vehicleScope)
        {
            var vehicleDeliveries = deliveries
                .Where(d => d.Assignments.Any(a => a.VehicleId == vehicle.VehicleId))
                .ToList();

            var daysUsed = vehicleDeliveries
                .Select(d => d.ScheduledDate.Date)
                .Distinct()
                .Count();

            model.Utilization.Add(new VehicleUtilizationRow
            {
                PlateNumber = vehicle.PlateNumber,
                VehicleName = $"{vehicle.Make} {vehicle.Model}",
                Status = vehicle.Status,
                Deliveries = vehicleDeliveries.Count,
                Completed = vehicleDeliveries.Count(d => d.Status == DeliveryStatus.Delivered),
                DaysUsed = daysUsed,
                UtilizationPercent = model.DaysInRange == 0
                    ? 0
                    : (int)Math.Round(daysUsed * 100.0 / model.DaysInRange),
                FuelCost = fuel.Where(f => f.VehicleID == vehicle.VehicleId).Sum(f => f.Cost),
                MaintenanceCost = maintenance.Where(m => m.VehicleId == vehicle.VehicleId).Sum(m => m.Cost)
            });
        }

        model.Utilization = model.Utilization
            .OrderByDescending(r => r.UtilizationPercent)
            .ThenBy(r => r.PlateNumber)
            .ToList();

        model.FleetUtilizationPercent = model.Utilization.Count == 0
            ? 0
            : (int)Math.Round(model.Utilization.Average(r => r.UtilizationPercent));

        // ---------- Driver performance ----------
        var openComplaints = await _db.DriverComplaints.AsNoTracking()
            .Where(c => c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.InReview)
            .GroupBy(c => c.DriverId)
            .Select(g => new { DriverId = g.Key, Count = g.Count() })
            .ToListAsync();

        foreach (var driver in drivers)
        {
            var driverDeliveries = deliveries
                .Where(d => d.Assignments.Any(a => a.DriverId == driver.DriverId && a.Status != AssignmentStatus.Cancelled))
                .ToList();

            var completed = driverDeliveries.Where(d => d.Status == DeliveryStatus.Delivered).ToList();

            model.DriverPerformance.Add(new DriverPerformanceRow
            {
                FullName = driver.FullName,
                EmploymentStatus = driver.EmploymentStatus,
                LicenseExpiryDate = driver.LicenseExpiryDate,
                LicenseExpired = driver.IsLicenseExpired,
                Assigned = driverDeliveries.Count,
                Completed = completed.Count,
                Failed = driverDeliveries.Count(d => d.Status == DeliveryStatus.Failed),
                OnTime = completed.Count(d => d.DeliveredAt != null && d.DeliveredAt <= d.ScheduledDate),
                OpenComplaints = openComplaints.FirstOrDefault(c => c.DriverId == driver.DriverId)?.Count ?? 0
            });
        }

        model.DriverPerformance = model.DriverPerformance
            .OrderByDescending(r => r.Completed)
            .ThenBy(r => r.FullName)
            .ToList();

        // ---------- Fuel consumption ----------
        model.Fuel = fuel
            .GroupBy(f => f.VehicleID)
            .Select(g => new FuelRow
            {
                PlateNumber = g.First().Vehicle?.PlateNumber ?? $"#{g.Key}",
                Refuels = g.Count(),
                Litres = g.Sum(f => f.Quantity),
                Cost = g.Sum(f => f.Cost)
            })
            .OrderByDescending(r => r.Cost)
            .ToList();

        model.FuelLitres = fuel.Sum(f => f.Quantity);
        model.FuelCost = fuel.Sum(f => f.Cost);

        // ---------- Maintenance cost ----------
        model.MaintenanceJobs = maintenance.Count(m => m.Status != MaintenanceStatus.Cancelled);
        model.MaintenanceCost = maintenance.Where(m => m.Status != MaintenanceStatus.Cancelled).Sum(m => m.Cost);

        model.MaintenanceByType = maintenance
            .Where(m => m.Status != MaintenanceStatus.Cancelled)
            .GroupBy(m => m.MaintenanceType)
            .Select(g => new MaintenanceTypeRow
            {
                Type = g.Key,
                Jobs = g.Count(),
                Cost = g.Sum(m => m.Cost)
            })
            .OrderByDescending(r => r.Cost)
            .ToList();

        // ---------- Fleet expense ----------
        model.OtherExpenseCost = expenses.Sum(e => e.Amount);

        return View(model);
    }
}
