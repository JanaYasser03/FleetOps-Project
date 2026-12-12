using FleetOps.Dtos.Response;
using FleetOps.Helpers;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Deliveries;
using FleetOps.Services.Recommendation;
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
    private readonly IDeliveryService _deliveries;
    private readonly IRecommendationService _recommendations;

    public DashboardApiController(
        IDashboardService dashboard,
        IDeliveryService deliveries,
        IRecommendationService recommendations)
    {
        _dashboard = dashboard;
        _deliveries = deliveries;
        _recommendations = recommendations;
    }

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

    /// <summary>
    /// The next Pending delivery the staff can act on (the customer has paid it), with the vehicles
    /// the recommendation service ranks for it. A suggestion only: assignment is still a human choice.
    /// </summary>
    [HttpGet("recommendations")]
    [ProducesResponseType(typeof(DashboardRecommendationsResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardRecommendationsResponse>> Recommendations(int take = 2)
    {
        var pending = await _deliveries.GetFilteredAsync(null, DeliveryStatus.Pending, null);

        Delivery? next = null;
        foreach (var delivery in pending.OrderBy(d => d.ScheduledDate))
        {
            // Assignment refuses an unpaid delivery, so recommending one would be advice nobody can act on.
            if (await _deliveries.IsPaidAsync(delivery.DeliveryId))
            {
                next = delivery;
                break;
            }
        }

        if (next is null) return new DashboardRecommendationsResponse();

        var result = await _recommendations.GetRecommendationsAsync(next.DeliveryId);

        return new DashboardRecommendationsResponse
        {
            DeliveryId = next.DeliveryId,
            Number = DeliveryDisplay.Number(next.DeliveryId),
            PickupAddress = next.PickupAddress,
            DeliveryAddress = next.DeliveryAddress,
            Priority = next.Priority.ToString(),
            AvailableDrivers = result.AvailableDrivers.Count,
            Vehicles = result.Vehicles
                .Take(Math.Clamp(take, 1, 5))
                .Select(r => new DashboardRecommendationVehicle
                {
                    VehicleId = r.Vehicle.VehicleId,
                    PlateNumber = r.Vehicle.PlateNumber,
                    VehicleName = $"{r.Vehicle.Make} {r.Vehicle.Model}".Trim(),
                    Capacity = r.Vehicle.Capacity,
                    Status = r.Vehicle.Status.ToString(),
                    Score = Math.Round(r.Score),
                    Reason = r.Reasons.FirstOrDefault() ?? string.Empty
                })
                .ToList()
        };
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
