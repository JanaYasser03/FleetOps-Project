using FleetOps.Models;

namespace FleetOps.Services.Recommendation;

/// <summary>
/// What the recommendation returns to the dispatcher.
/// Only vehicles and drivers that passed the mandatory checks are included.
/// The dispatcher still reviews and confirms the final choice.
/// </summary>
public class RecommendationResult
{
    /// <summary>Eligible vehicles, best first.</summary>
    public List<VehicleRecommendation> Vehicles { get; set; } = new();

    /// <summary>Drivers who are available for this delivery.</summary>
    public List<Driver> AvailableDrivers { get; set; } = new();
}

/// <summary>One ranked vehicle with the reasons behind its score.</summary>
public class VehicleRecommendation
{
    public Vehicle Vehicle { get; set; } = null!;

    /// <summary>0 to 100. Higher is better.</summary>
    public decimal Score { get; set; }

    /// <summary>Short sentences that explain the score.</summary>
    public List<string> Reasons { get; set; } = new();
}
