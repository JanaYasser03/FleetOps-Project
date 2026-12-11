using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.Helpers;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class DeliverySummary
{
    public int DeliveryId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string PickupAddress { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;

    public static DeliverySummary From(Delivery d) => new()
    {
        DeliveryId = d.DeliveryId,
        Number = DeliveryDisplay.Number(d.DeliveryId),
        PickupAddress = d.PickupAddress,
        DeliveryAddress = d.DeliveryAddress,
        ScheduledDate = d.ScheduledDate,
        Priority = d.Priority.ToString(),
        Status = d.Status.ToString()
    };
}
