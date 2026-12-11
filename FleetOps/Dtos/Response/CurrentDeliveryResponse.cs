using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class CurrentDeliveryResponse
{
    public DeliverySummary Delivery { get; set; } = null!;
    /// <summary>0 = Pending, 1 = Assigned, 2 = In transit, 3 = Delivered.</summary>
    public int ProgressStep { get; set; }
    public string? DriverName { get; set; }
    public string? Vehicle { get; set; }
}
