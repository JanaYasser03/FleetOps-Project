namespace FleetOps.Services.Recommendation;

public interface IRecommendationService
{
    /// <summary>
    /// Step 1 of the recommendation: the mandatory (eligibility) checks.
    /// Returns the vehicles and drivers that can be considered for the delivery.
    /// Ranking / scoring is NOT done here yet (the team has not agreed the criteria and weights).
    /// </summary>
    Task<RecommendationResult> GetEligibleResourcesAsync(RecommendationRequest request);
}
