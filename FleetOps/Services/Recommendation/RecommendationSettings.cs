namespace FleetOps.Services.Recommendation;

/// <summary>
/// PROPOSED values only: the team has not agreed the ranking criteria and weights yet.
/// Change the numbers here and nowhere else.
/// </summary>
public static class RecommendationSettings
{
    /// <summary>How much "how well the vehicle size fits the delivery" counts (0 to 1).</summary>
    public const decimal CapacityFitWeight = 0.6m;

    /// <summary>How much "how little the vehicle was used recently" counts (0 to 1).</summary>
    public const decimal UtilizationWeight = 0.4m;

    /// <summary>Recent assignments are counted over this many days.</summary>
    public const int UtilizationWindowDays = 30;
}
