using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.Services.Deliveries;
using FleetOps.ViewModels;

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

    public DeliveryPriority Priority { get; set; }

    public List<DeliveryItemApiRequest> Items { get; set; } = new();
}
