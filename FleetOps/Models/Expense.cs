namespace FleetOps.Models;

public class Expense
{
    public int ExpenseId { get; set; }

    [Display(Name = "Vehicle")]
    [Range(1, int.MaxValue, ErrorMessage = "Please choose a vehicle.")]
    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }

    [Display(Name = "Driver")]
    public int? DriverId { get; set; }
    public Driver? Driver { get; set; }

    [Display(Name = "Delivery")]
    public int? DeliveryId { get; set; }

    [Display(Name = "Recorded by")]
    public string RecordedByUserId { get; set; } = string.Empty;
    public ApplicationUser? RecordedByUser { get; set; }

    [Required, StringLength(50)]
    [Display(Name = "Expense type")]
    public string ExpenseType { get; set; } = string.Empty;

    [Range(0.01, 99999999.99, ErrorMessage = "Amount must be greater than 0.")]
    public decimal Amount { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Expense date")]
    public DateOnly ExpenseDate { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }
}