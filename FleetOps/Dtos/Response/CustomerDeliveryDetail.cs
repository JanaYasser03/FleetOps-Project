using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class CustomerDeliveryDetail
{
    public DeliverySummary Delivery { get; set; } = null!;
    public string? DriverName { get; set; }
    public string? Vehicle { get; set; }
    public List<ItemResponse> Items { get; set; } = new();
    public List<HistoryResponse> History { get; set; } = new();
}
