namespace FleetOps.Services.Pricing;

public class PricingService : IPricingService
{
    private readonly PricingSettings _settings;

    public PricingService(PricingSettings settings)
    {
        _settings = settings;
    }

    public decimal CalculatePrice(decimal weight, decimal distance)
    {
        if (weight <= 0)
            throw new ArgumentException("Weight must be greater than zero.");

        if (distance <= 0)
            throw new ArgumentException("Distance must be greater than zero.");

        var price = (weight * _settings.PricePerKg)
                  + (distance * _settings.PricePerKm);

        return Math.Round(price, 2);
    }
}