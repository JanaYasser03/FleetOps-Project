using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public class FuelRecord
{
    public int FuelRecordId { get; set; }

    [Display(Name = "Vehicle")]
    [Range(1, int.MaxValue, ErrorMessage = "Please choose a vehicle.")]
    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }

    [Display(Name = "Driver")]
    public int? DriverId { get; set; }
    public Driver? Driver { get; set; }

    [Display(Name = "Delivery")]
    public int? DeliveryId { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Fuel date")]
    public DateOnly FuelDate { get; set; }

    [Range(0.01, 99999999.99, ErrorMessage = "Quantity must be greater than 0.")]
    [Display(Name = "Quantity (litres)")]
    public decimal Quantity { get; set; }

    [Range(0, 99999999.99, ErrorMessage = "Cost cannot be negative.")]
    public decimal Cost { get; set; }

    [Range(0, 9999999999.99, ErrorMessage = "Mileage cannot be negative.")]
    [Display(Name = "Mileage at refuel (km)")]
    public decimal MileageAtRefuel { get; set; }

    [StringLength(150)]
    [Display(Name = "Fuel station")]
    public string? FuelStation { get; set; }
}