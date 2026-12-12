using FleetOps.Helpers;
using FleetOps.Models;

namespace FleetOps.Dtos.Response;

public class DriverDeliveryResponse
{
    public int DeliveryId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string PickupAddress { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public string Items { get; set; } = string.Empty;
    public decimal WeightKg { get; set; }
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }

    /// <summary>Vehicle of the driver's assignment for this delivery.</summary>
    public int? VehicleId { get; set; }
    public string? VehiclePlate { get; set; }

    public static DriverDeliveryResponse From(Delivery d)
    {
        var weight = d.Items.Sum(i => i.UnitWeight * i.Quantity);
        return new DriverDeliveryResponse
        {
            DeliveryId = d.DeliveryId,
            Number = FleetOps.Helpers.DeliveryDisplay.Number(d.DeliveryId),
            CustomerName = d.Customer?.FullName,
            CustomerPhone = d.Customer?.PhoneNumber,
            PickupAddress = d.PickupAddress,
            DeliveryAddress = d.DeliveryAddress,
            Items = string.Join(", ", d.Items.Select(i => $"{i.ItemName} x{i.Quantity}")),
            WeightKg = weight > 0 ? weight : d.RequiredCapacity,
            Priority = d.Priority.ToString(),
            Status = d.Status.ToString(),
            ScheduledDate = d.ScheduledDate
        };
    }
}
