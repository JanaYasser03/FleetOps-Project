namespace FleetOps.Services.Recommendation;

/// <summary>
/// What the dispatcher needs for one delivery. This is the input of the recommendation.
/// </summary>
public class RecommendationRequest
{
    /// <summary>Capacity the delivery needs (same unit as Vehicle.Capacity, kg).</summary>
    public decimal RequiredCapacity { get; set; }

    /// <summary>Start of the delivery time window.</summary>
    public DateTime Start { get; set; }

    /// <summary>End of the delivery time window. Must be after Start.</summary>
    public DateTime End { get; set; }
}
