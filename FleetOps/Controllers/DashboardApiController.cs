using FleetOps.Dtos.Response;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/dashboard")]
[Produces("application/json")]
[Authorize(Roles = FleetRoles.StaffRoles)]
public class DashboardApiController : ControllerBase
{
    private readonly IDashboardService _dashboard;
    public DashboardApiController(IDashboardService dashboard) => _dashboard = dashboard;

    [HttpGet("summary")]
    [ProducesResponseType(typeof(DashboardSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardSummaryResponse>> Summary()
    {
        var s = await _dashboard.GetSummaryAsync();
        return new DashboardSummaryResponse
        {
            TotalDeliveries = s.TotalDeliveries,
            PendingDeliveries = s.PendingDeliveries,
            ActiveDeliveries = s.ActiveDeliveries,
            DeliveredDeliveries = s.DeliveredDeliveries,
            CompletionRatePercent = s.CompletionRatePercent,
            OpenComplaints = s.OpenComplaints,
            TotalCustomers = s.TotalCustomers,
            TotalVehicles = s.TotalVehicles,
            AvailableVehicles = s.AvailableVehicles,
            TotalDrivers = s.TotalDrivers,
            ActiveDrivers = s.ActiveDrivers,
            MaintenanceDueNext7Days = s.MaintenanceDueNext7Days,
            OverdueMaintenance = s.OverdueMaintenance
        };
    }

    [HttpGet("activity")]
    [ProducesResponseType(typeof(List<DeliveryActivityResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DeliveryActivityResponse>>> Activity()
    {
        var days = await _dashboard.GetActivityAsync();
        return days.Select(d => new DeliveryActivityResponse
        {
            Date = d.Date,
            DayLabel = d.DayLabel,
            DeliveredCount = d.DeliveredCount,
            InProgressCount = d.InProgressCount
        }).ToList();
    }

    [HttpGet("recent-deliveries")]
    [ProducesResponseType(typeof(List<DashboardRecentDeliveryResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<DashboardRecentDeliveryResponse>>> RecentDeliveries(int take = 5)
    {
        var deliveries = await _dashboard.GetRecentDeliveriesAsync(take);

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
