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

    [Column(TypeName = "decimal(10,2)")]
    public decimal Quantity { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal Cost { get; set; }

    public int MileageAtRefuel { get; set; }

    [Required]
    [StringLength(100)]
    public string FuelStation { get; set; } = string.Empty;

    public Vehicle Vehicle { get; set; } = null!;
    public Driver? Driver { get; set; }
}
