using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models.ViewModels;

public class StaffCreateDeliveryViewModel
{
    [Required]
    [Display(Name = "Customer")]
    public int CustomerId { get; set; }

    [Required, StringLength(300)]
    [Display(Name = "Pickup address")]
    public string PickupAddress { get; set; } = string.Empty;

    [Required, StringLength(300)]
    [Display(Name = "Delivery address")]
    public string DeliveryAddress { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Scheduled date")]
    public DateTime ScheduledDate { get; set; } = DateTime.Today.AddDays(1);

    [Range(0.1, 1000)]
    [Display(Name = "Duration (hours)")]
    public decimal DurationHours { get; set; }

    [Range(0.01, 99999999.99)]
    [Display(Name = "Required capacity (kg)")]
    public decimal RequiredCapacity { get; set; }

    public DeliveryPriority Priority { get; set; } = DeliveryPriority.Normal;

    [Required(ErrorMessage = "Please choose the governorate.")]
    [StringLength(60)]
    [Display(Name = "Governorate")]
    public string Governorate { get; set; } = string.Empty;
}
