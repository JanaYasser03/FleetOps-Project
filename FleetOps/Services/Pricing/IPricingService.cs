namespace FleetOps.Services.Pricing;

public interface IPricingService
{
    decimal CalculatePrice(decimal weight, decimal distance);
}