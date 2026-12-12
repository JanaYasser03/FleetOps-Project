namespace FleetOps.Dtos.Response;

public class HistoryResponse
{
    public string Status { get; set; } = string.Empty;
    public DateTime At { get; set; }

    /// <summary>What happened, when the row is not a plain status change (price, payment, assignment).</summary>
    public string? Notes { get; set; }
}
