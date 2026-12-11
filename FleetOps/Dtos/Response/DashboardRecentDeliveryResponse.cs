using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class DashboardRecentDeliveryResponse
{
    public int DeliveryId { get; set; }
    public string? CustomerName { get; set; }
    public string DeliveryAddress { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public DeliveryStatus Status { get; set; }
    public string? DriverName { get; set; }
    public string? VehiclePlate { get; set; }
}
