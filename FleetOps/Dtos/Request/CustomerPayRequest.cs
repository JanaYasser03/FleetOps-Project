using FleetOps.Models;

namespace FleetOps.Dtos.Request;

public class CustomerPayRequest
{
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public string? TransactionReference { get; set; }
}
