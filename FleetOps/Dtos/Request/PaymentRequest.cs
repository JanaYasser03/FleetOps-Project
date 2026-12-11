using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Request;

public class PaymentRequest
{
    [Range(1, int.MaxValue)]
    public int DeliveryId { get; set; }

    [Range(0.01, 99999999.99)]
    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public DateTime? PaymentDate { get; set; }

    [StringLength(150)]
    public string? TransactionReference { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
