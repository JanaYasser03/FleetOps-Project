using FleetOps.Models;

namespace FleetOps.Services.Recommendation;

/// <summary>A vehicle that already passed the mandatory checks, plus the number used for ranking.</summary>
public class VehicleScoreInput
{
    public Vehicle Vehicle { get; set; } = null!;

    /// <summary>Assignments of this vehicle in the last UtilizationWindowDays days (cancelled ones not counted).</summary>
    public int RecentAssignments { get; set; }
}

/// <summary>
/// Ranks eligible vehicles. No database here, so it is easy to unit test.
/// Both criteria are turned into a 0..1 value first, so different units can be combined.
/// </summary>
public static class VehicleScorer
{
    public static List<VehicleRecommendation> Rank(IEnumerable<VehicleScoreInput> candidates, decimal requiredCapacity)
    {
        var list = candidates.ToList();
        if (list.Count == 0) return new List<VehicleRecommendation>();

        var maxAssignments = list.Max(c => c.RecentAssignments);

        var ranked = list.Select(c =>
        {
            var capacity = c.Vehicle.Capacity;

            // Capacity fit: 1 = the vehicle is exactly the size needed, closer to 0 = much bigger than needed.
            var fit = capacity <= 0 ? 0m : Math.Min(1m, requiredCapacity / capacity);

            // Utilization: 1 = least used vehicle, 0 = most used vehicle (of the eligible ones).
            var utilization = maxAssignments == 0 ? 1m : 1m - (decimal)c.RecentAssignments / maxAssignments;

            var score = 100m * (RecommendationSettings.CapacityFitWeight * fit
                              + RecommendationSettings.UtilizationWeight * utilization);

            return new VehicleRecommendation
            {
                Vehicle = c.Vehicle,
                Score = Math.Round(score, 1),
                Reasons = new List<string>
                {
                    $"Needs {requiredCapacity:N0} kg of the vehicle's {capacity:N0} kg capacity ({fit:P0} used).",
                    $"{c.RecentAssignments} assignment(s) in the last {RecommendationSettings.UtilizationWindowDays} days."
                }
            };
        });

        // Same score: the smaller vehicle first, then by plate number, so the order is always the same.
        return ranked
            .OrderByDescending(r => r.Score)
            .ThenBy(r => r.Vehicle.Capacity)
            .ThenBy(r => r.Vehicle.PlateNumber)
            .ToList();
    }
}
