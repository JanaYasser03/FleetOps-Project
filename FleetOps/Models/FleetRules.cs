namespace FleetOps.Models;

/// <summary>Small shared constants for the fleet feature.</summary>
public static class FleetRules
{
    /// <summary>A document or licence is shown as "expiring soon" this many days before its expiry date.</summary>
    public const int ExpiryWarningDays = 30;

    /// <summary>
    /// Team decision: a vehicle whose Registration or Insurance is expired can NOT be assigned.
    /// (If a newer, valid document of the same type exists, the vehicle is fine again.)
    /// </summary>
    public static readonly DocumentType[] RequiredDocumentTypes = { DocumentType.Registration, DocumentType.Insurance };

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
}
