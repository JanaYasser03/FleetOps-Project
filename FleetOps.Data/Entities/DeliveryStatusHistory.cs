using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public class DeliveryStatusHistory
{
    public int HistoryId { get; set; }

    public int DeliveryId { get; set; }
    public Delivery? Delivery { get; set; }

    [Display(Name = "Changed by")]
    public string ChangedByUserId { get; set; } = string.Empty;
    public ApplicationUser? ChangedByUser { get; set; }

    [Display(Name = "Previous status")]
    public DeliveryStatus? PreviousStatus { get; set; }

    [Display(Name = "New status")]
    public DeliveryStatus NewStatus { get; set; }

    [Display(Name = "Changed at")]
    public DateTime ChangedAt { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
