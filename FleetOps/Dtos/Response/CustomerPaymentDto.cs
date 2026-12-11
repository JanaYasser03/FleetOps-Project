namespace FleetOps.Dtos.Response;

public class CustomerPaymentDto
{
    public int PaymentId { get; set; }
    public int DeliveryId { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime PaymentDate { get; set; }
    public string? TransactionReference { get; set; }
    public string? Notes { get; set; }
}
