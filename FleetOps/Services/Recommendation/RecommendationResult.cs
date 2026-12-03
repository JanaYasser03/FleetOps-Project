using FleetOps.Models;

namespace FleetOps.Services.Recommendation;

/// <summary>
/// What the recommendation returns to the dispatcher.
/// Both lists only contain resources that passed the mandatory checks.
/// The dispatcher still reviews and confirms the final choice.
/// </summary>
public class RecommendationResult
{
    /// <summary>Vehicles that passed the mandatory checks (smallest suitable vehicle first).</summary>
    public List<Vehicle> EligibleVehicles { get; set; } = new();

    /// <summary>Drivers who are available for the whole time window.</summary>
    public List<Driver> AvailableDrivers { get; set; } = new();
}
