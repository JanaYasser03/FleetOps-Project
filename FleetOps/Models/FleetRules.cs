namespace FleetOps.Models;

public static class FleetRules
{
    public const int ExpiryWarningDays = 30;

    public static readonly DocumentType[] RequiredDocumentTypes = { DocumentType.Registration, DocumentType.Insurance };

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Today);
}
