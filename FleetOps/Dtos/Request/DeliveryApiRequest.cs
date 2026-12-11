using FleetOps.Models;
using FleetOps.Services.Deliveries;
using System.ComponentModel.DataAnnotations;

namespace FleetOps.Dtos.Request;

public class DeliveryApiRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Please choose the customer.")]
    public int CustomerId { get; set; }

    [Required, StringLength(300)]
    public string PickupAddress { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string DeliveryAddress { get; set; } = string.Empty;

    public DateTime ScheduledDate { get; set; }

    [Range(typeof(decimal), "0.1", "1000")]
    public decimal DurationHours { get; set; } = DeliveryService.DefaultDurationHours;

    [Range(0.01, 99999999.99, ErrorMessage = "Required capacity must be greater than 0.")]
    public decimal RequiredCapacity { get; set; }

    [Required(ErrorMessage = "Please choose the governorate so the delivery can be priced.")]
    [StringLength(60)]
    public string Governorate { get; set; } = string.Empty;

    public DeliveryPriority Priority { get; set; }

    public List<DeliveryItemApiRequest> Items { get; set; } = new();
}
