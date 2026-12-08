using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FleetOps.Models;

public class Expense
{
    [Key]
    public int ExpenseID { get; set; }
    public int VehicleID { get; set; }
    public int DriverID { get; set; }
    public int DeliveryID { get; set; }
    public string ApplicationUserID { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string ExpenseType { get; set; } = string.Empty;

    [Column(TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }

    public DateTime ExpenseDate { get; set; }

    public string? Description { get; set; }

    public Vehicle Vehicle { get; set; } = null!;
    public Driver Driver { get; set; } = null!;
    public Delivery Delivery { get; set; } = null!;
    public ApplicationUser ApplicationUser { get; set; } = null!;
}
