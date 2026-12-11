using FleetOps.Models;

namespace FleetOps.Dtos.Response;

public class DeliveryApiResponse
{
    public int DeliveryId { get; set; }
    public int CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public string PickupAddress { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public decimal DurationHours { get; set; }
    public decimal RequiredCapacity { get; set; }
    public DeliveryPriority Priority { get; set; }
    public DeliveryStatus Status { get; set; }
    public string? Governorate { get; set; }
    public decimal? TotalPrice { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
}
