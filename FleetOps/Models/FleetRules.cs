namespace FleetOps.Models;

/// <summary>Small shared constants for the fleet feature.</summary>
public static class FleetRules
{
    /// <summary>A document or licence is shown as "expiring soon" this many days before its expiry date.</summary>
    public const int ExpiryWarningDays = 30;

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
}
