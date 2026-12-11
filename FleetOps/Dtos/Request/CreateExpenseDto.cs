using System.ComponentModel.DataAnnotations;

namespace FleetOps.Dtos.Request;

public class CreateExpenseDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Please choose a vehicle.")]
    public int VehicleID { get; set; }

    /// <summary>Ignored for drivers (taken from their own account). Required for Admin / FleetManager / Dispatcher.</summary>
    public int? DriverID { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please choose a delivery.")]
    public int DeliveryID { get; set; }

    [Required, StringLength(50)]
    public string ExpenseType { get; set; } = string.Empty;

    [Range(0.01, 99999999.99)]
    public decimal Amount { get; set; }

    public DateTime? ExpenseDate { get; set; }

    [StringLength(1000)]
    public string? Description { get; set; }
}
