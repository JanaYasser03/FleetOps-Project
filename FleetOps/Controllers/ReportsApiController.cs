using FleetOps.Dtos.Response;
using FleetOps.Security;
using FleetOps.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

/// <summary>Fleet management analytics and cost reports.</summary>
[ApiController]
[Route("api/reports")]
[Produces("application/json")]
[Authorize(Roles = FleetRoles.Admin + "," + FleetRoles.FleetManager)]
public class ReportsApiController : ControllerBase
{
    private readonly IReportService _reports;

    public ReportsApiController(IReportService reports) => _reports = reports;

    /// <summary>Fleet utilization, driver performance, fuel, maintenance and expense report for a date range.</summary>
    [HttpGet("fleet")]
    [ProducesResponseType(typeof(FleetReportApiResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<FleetReportApiResponse>> Fleet(DateOnly? from, DateOnly? to, int? vehicleId)
    {
        var r = await _reports.GetFleetReportAsync(from, to, vehicleId);

        return new FleetReportApiResponse
        {
            From = r.From,
            To = r.To,
            VehicleId = r.VehicleId,
            DaysInRange = r.DaysInRange,
            TotalDeliveries = r.TotalDeliveries,
            TotalVehicles = r.TotalVehicles,
            AvailableVehicles = r.AvailableVehicles,
            AssignedVehicles = r.AssignedVehicles,
            UnderMaintenanceVehicles = r.UnderMaintenanceVehicles,
            OutOfServiceVehicles = r.OutOfServiceVehicles,
            TotalDrivers = r.TotalDrivers,
            ActiveDrivers = r.ActiveDrivers,
            AvailableDriversNow = r.AvailableDriversNow,
            DocumentsExpiringSoon = r.DocumentsExpiringSoon,
            DocumentsExpired = r.DocumentsExpired,
            FleetUtilizationPercent = r.FleetUtilizationPercent,
            Utilization = r.Utilization,
            DriverPerformance = r.DriverPerformance,
            FuelLitres = r.FuelLitres,
            FuelCost = r.FuelCost,
            Fuel = r.Fuel,
            MaintenanceJobs = r.MaintenanceJobs,
            MaintenanceCost = r.MaintenanceCost,
            MaintenanceByType = r.MaintenanceByType,
            OtherExpenseCost = r.OtherExpenseCost,
            GrandTotal = r.GrandTotal
        };
    }
}
