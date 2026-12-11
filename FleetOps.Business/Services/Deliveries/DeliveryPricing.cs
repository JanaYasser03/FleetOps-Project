using FleetOps.Models;
using FleetOps.Services.Pricing;

namespace FleetOps.Services.Deliveries;

public interface IDeliveryPricing
{
    /// <summary>Billable weight of the delivery: the sum of its items, or the required capacity when it has none.</summary>
    decimal WeightFor(Delivery delivery);

    /// <summary>Distance of the delivery: its own distance, the route's estimated distance, or the default below.</summary>
    decimal DistanceFor(Delivery delivery);

    /// <summary>Price of the delivery from the PricingSettings rates (per kg and per km).</summary>
    decimal PriceFor(Delivery delivery);
}

public class DeliveryPricing : IDeliveryPricing
{
    /// <summary>
    /// Nothing in the app fills Delivery.DistanceKm yet, and a delivery is priced when it is created,
    /// before a route exists. Without a distance the price would be zero and the customer could never
    /// pay, so a delivery with no distance is priced as this many kilometres. Replace it once the team
    /// has a real distance (geocoding or a distance field on the request form).
    /// </summary>
    public const decimal DefaultDistanceKm = 10m;

    private readonly IPricingService _pricing;

    public DeliveryPricing(IPricingService pricing)
    {
        _pricing = pricing;
    }

    public decimal WeightFor(Delivery delivery)
    {
        var fromItems = delivery.Items?.Sum(i => i.UnitWeight * i.Quantity) ?? 0m;

        if (fromItems > 0)
            return fromItems;

        return delivery.RequiredCapacity > 0 ? delivery.RequiredCapacity : 1m;
    }

    public decimal DistanceFor(Delivery delivery)
    {
        if (delivery.DistanceKm is > 0)
            return delivery.DistanceKm.Value;

        if (delivery.Route is { EstimatedDistance: > 0 })
            return delivery.Route.EstimatedDistance;

        return DefaultDistanceKm;
    }

    public decimal PriceFor(Delivery delivery)
        => _pricing.CalculatePrice(WeightFor(delivery), DistanceFor(delivery));
}
