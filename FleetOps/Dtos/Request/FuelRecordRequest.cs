using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Request;

/// <summary>Data sent when creating or replacing a fuel record.</summary>
public class FuelRecordRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Please give a vehicle id.")]
    public int VehicleId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please give a driver id.")]
    public int DriverId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please give a delivery id.")]
    public int DeliveryId { get; set; }

    public DateTime FuelDate { get; set; }

    /// <summary>Litres of fuel.</summary>
    [Range(0.01, 99999999.99, ErrorMessage = "Quantity must be greater than 0.")]
    public decimal Quantity { get; set; }

    [Range(0, 99999999.99, ErrorMessage = "Cost cannot be negative.")]
    public decimal Cost { get; set; }

    /// <summary>Odometer reading in km at the time of refuelling.</summary>
    [Range(0, int.MaxValue, ErrorMessage = "Mileage cannot be negative.")]
    public int MileageAtRefuel { get; set; }

    [Required, StringLength(100)]
    public string FuelStation { get; set; } = string.Empty;
}
