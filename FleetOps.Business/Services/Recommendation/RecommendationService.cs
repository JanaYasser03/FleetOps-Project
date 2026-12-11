using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Services.Deliveries;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Services.Recommendation;

public class RecommendationService : IRecommendationService
{
    private readonly IDeliveryService _deliveries;
    private readonly ApplicationDbContext _db;

    public RecommendationService(IDeliveryService deliveries, ApplicationDbContext db)
    {
        _deliveries = deliveries;
        _db = db;
    }

    public async Task<RecommendationResult> GetRecommendationsAsync(int deliveryId)
    {
        var result = new RecommendationResult();

        var delivery = await _deliveries.GetByIdAsync(deliveryId);
        if (delivery == null) return result;

        // Mandatory checks (status, capacity, expired documents, overlapping deliveries, shifts)
        // are already done by the delivery service, so they are not repeated here.
        var vehicles = await _deliveries.GetAvailableVehiclesAsync(deliveryId);
        result.AvailableDrivers = await _deliveries.GetAvailableDriversAsync(deliveryId);

        if (vehicles.Count == 0) return result;

        // How many (not cancelled) assignments each eligible vehicle had recently.
        var since = DateTime.UtcNow.AddDays(-RecommendationSettings.UtilizationWindowDays);
        var vehicleIds = vehicles.Select(v => v.VehicleId).ToList();

        var counts = await _db.DeliveryAssignments
            .Where(a => vehicleIds.Contains(a.VehicleId)
                     && a.AssignedAt >= since
                     && a.Status != AssignmentStatus.Cancelled)
            .GroupBy(a => a.VehicleId)
            .Select(g => new { VehicleId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.VehicleId, x => x.Count);

        var inputs = vehicles.Select(v => new VehicleScoreInput
        {
            Vehicle = v,
            RecentAssignments = counts.GetValueOrDefault(v.VehicleId)
        });

        result.Vehicles = VehicleScorer.Rank(inputs, delivery.RequiredCapacity);

        // TODO (waiting for the team):
        //  - maintenance check from MaintenanceRecord (Menna's work is not in main yet)
        //  - fuel cost from FuelRecord (same)
        return result;
    }
}
