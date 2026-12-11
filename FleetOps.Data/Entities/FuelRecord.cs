using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FleetOps.Models;

public class FuelRecord
{
    [Key]
    public int FuelRecordID { get; set; }
    public int VehicleID { get; set; }
    public int DriverID { get; set; }
    public int DeliveryID { get; set; }
    public DateTime FuelDate { get; set; }

    [Range(0.01, 99999999.99, ErrorMessage = "Quantity must be greater than zero.")]
    [Column(TypeName = "decimal(10,2)")]
    public decimal Quantity { get; set; }

    [Range(0, 99999999.99, ErrorMessage = "Cost cannot be negative.")]
    [Column(TypeName = "decimal(10,2)")]
    public decimal Cost { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Mileage cannot be negative.")]
    public int MileageAtRefuel { get; set; }

    [Required]
    [StringLength(100)]
    public string FuelStation { get; set; } = string.Empty;

    public Vehicle? Vehicle { get; set; }
    public Driver? Driver { get; set; }
}
