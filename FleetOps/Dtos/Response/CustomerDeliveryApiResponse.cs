using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class CustomerDeliveryApiResponse
{
    public int DeliveryId { get; set; }
    public string PickupAddress { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public DeliveryStatus Status { get; set; }
    public DeliveryPriority Priority { get; set; }
}
