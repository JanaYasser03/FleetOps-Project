using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class FuelSummaryResponse
{
    public int VehicleId { get; set; }
    public string VehiclePlate { get; set; } = string.Empty;
    public int Refuels { get; set; }
    public decimal TotalQuantity { get; set; }
    public decimal TotalCost { get; set; }
}
