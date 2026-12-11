using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FleetOps.Models;

public class Payment
{
    public int PaymentId { get; set; }

    [Required]
    public int DeliveryId { get; set; }
    public Delivery? Delivery { get; set; }

    [Range(0.01, 99999999.99)]
    [Column(TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;

    [StringLength(150)]
    public string? TransactionReference { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public string RecordedByUserId { get; set; } = string.Empty;
    public ApplicationUser? RecordedByUser { get; set; }
}

public enum PaymentMethod
{
    Cash,
    BankTransfer,
    Card
}

public enum PaymentStatus
{
    Pending,
    Paid,
    Failed,
    Refunded
}
