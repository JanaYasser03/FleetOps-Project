using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class CustomerDashboardResponse
{
    public string CustomerName { get; set; } = string.Empty;
    public int Active { get; set; }
    public int Delivered { get; set; }
    public int Cancelled { get; set; }
    public int Total { get; set; }
    public CurrentDeliveryResponse? Current { get; set; }
    public List<DeliverySummary> Recent { get; set; } = new();
}
