using FleetOps.Models;
using FleetOps.Services.Pricing;

namespace FleetOps.Services.Deliveries;

public interface IDeliveryPricing
{
    /// <summary>Governorates that can be chosen on the request forms, in configuration order.</summary>
    IReadOnlyList<string> Governorates { get; }

    /// <summary>Flat price of a governorate, or null when the governorate is empty or not priced.</summary>
    decimal? PriceFor(string? governorate);

    /// <summary>Price of the delivery, from its governorate.</summary>
    decimal? PriceFor(Delivery delivery);
}

/// <summary>
/// Delivery price = the flat GovernoratePrices price of the delivery's governorate.
/// No weight or distance is added: the price is exactly the governorate price.
/// </summary>
public class DeliveryPricing : IDeliveryPricing
{
    private readonly GovernoratePrices _prices;

    public DeliveryPricing(GovernoratePrices prices)
    {
        _prices = prices;
    }

    public IReadOnlyList<string> Governorates => _prices.Names;

    public decimal? PriceFor(string? governorate) => _prices.PriceFor(governorate);

    public decimal? PriceFor(Delivery delivery) => _prices.PriceFor(delivery.Governorate);
}
