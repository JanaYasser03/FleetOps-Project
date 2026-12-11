using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class FuelRecordResponse
{
    public int FuelRecordId { get; set; }
    public int VehicleId { get; set; }
    public string VehiclePlate { get; set; } = string.Empty;
    public int DriverId { get; set; }
    public string? DriverName { get; set; }
    public int DeliveryId { get; set; }
    public DateTime FuelDate { get; set; }
    public decimal Quantity { get; set; }
    public decimal Cost { get; set; }
    public int MileageAtRefuel { get; set; }
    public string FuelStation { get; set; } = string.Empty;
}
