namespace FleetOps.Services.Recommendation;

public interface IRecommendationService
{
    /// <summary>
    /// Recommends vehicles (ranked, with reasons) and lists available drivers for one delivery.
    /// Eligibility (status, capacity, expired documents, overlapping deliveries, driver shifts)
    /// comes from IDeliveryService. This service adds the ranking on top.
    /// Returns an empty result when the delivery does not exist.
    /// </summary>
    Task<RecommendationResult> GetRecommendationsAsync(int deliveryId);
}
