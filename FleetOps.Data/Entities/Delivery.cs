using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FleetOps.Models;

public class Delivery
{
    public int DeliveryId { get; set; }

    [Range(typeof(decimal), "0.1", "1000")]
    public decimal DurationHours { get; set; }

    [Required(ErrorMessage = "Please choose the customer.")]
    [Display(Name = "Customer")]
    public int CustomerId { get; set; }
    public Customer? Customer { get; set; }

    [Display(Name = "Created by")]
    public string CreatedByUserId { get; set; } = string.Empty;
    public ApplicationUser? CreatedByUser { get; set; }

    [Required, StringLength(300)]
    [Display(Name = "Pickup address")]
    public string PickupAddress { get; set; } = string.Empty;

    [Required, StringLength(300)]
    [Display(Name = "Delivery address")]
    public string DeliveryAddress { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Scheduled date")]
    public DateTime ScheduledDate { get; set; }

    [Range(0.01, 99999999.99, ErrorMessage = "Required capacity must be greater than 0.")]
    [Display(Name = "Required capacity (kg)")]
    public decimal RequiredCapacity { get; set; }

    /// <summary>
    /// Governorate the delivery is priced on. The price comes from the GovernoratePrices config section.
    /// </summary>
    [StringLength(60)]
    [Display(Name = "Governorate")]
    public string? Governorate { get; set; }

    [Range(0.01, 100000)]
    [Display(Name = "Distance (km)")]
    public decimal? DistanceKm { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Total Price")]
    public decimal? TotalPrice { get; set; }

    public DeliveryPriority Priority { get; set; }

    public DeliveryStatus Status { get; set; }

    [Display(Name = "Created at")]
    public DateTime CreatedAt { get; set; }

    [Display(Name = "Delivered at")]
    public DateTime? DeliveredAt { get; set; }

    /// <summary>
    /// Read-only helper (no setter, so EF Core does not create a column):
    /// the scheduled start has passed and the delivery is still open.
    /// </summary>
    public bool IsDelayed =>
        Status != DeliveryStatus.Delivered &&
        Status != DeliveryStatus.Cancelled &&
        Status != DeliveryStatus.Failed &&
        ScheduledDate < DateTime.Now;

    public ICollection<DeliveryItem> Items { get; set; } = new List<DeliveryItem>();
    public ICollection<DeliveryAssignment> Assignments { get; set; } = new List<DeliveryAssignment>();
    public ICollection<DeliveryStatusHistory> StatusHistory { get; set; } = new List<DeliveryStatusHistory>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public Route? Route { get; set; }
}
