namespace FleetOps.Services.Pricing;

/// <summary>
/// Flat delivery price per governorate, read from the GovernoratePrices section of appsettings.
/// One price per governorate, no weight or distance surcharge.
/// </summary>
public class GovernoratePrices
{
    public GovernoratePrices(IReadOnlyDictionary<string, decimal> prices)
    {
        Prices = prices;
    }

    public IReadOnlyDictionary<string, decimal> Prices { get; }

    /// <summary>Governorate names in the order they are listed in configuration, for the dropdowns.</summary>
    public IReadOnlyList<string> Names => Prices.Keys.ToList();

    /// <summary>Price for a governorate, or null when it is empty or not in the list.</summary>
    public decimal? PriceFor(string? governorate)
    {
        if (string.IsNullOrWhiteSpace(governorate))
            return null;

        return Prices.TryGetValue(governorate.Trim(), out var price) ? price : null;
    }
}
