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

    [Range(0.01, 99999999.99, ErrorMessage = "Amount must be greater than zero.")]
    [Column(TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }

    public DateTime ExpenseDate { get; set; }

    public string? Description { get; set; }

    public Vehicle? Vehicle { get; set; }
    public Driver? Driver { get; set; }
    public Delivery? Delivery { get; set; }
    public ApplicationUser? ApplicationUser { get; set; }
}
