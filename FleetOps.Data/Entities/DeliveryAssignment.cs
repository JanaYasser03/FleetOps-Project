using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public class DeliveryAssignment
{
    [Key]
    public int AssignmentId { get; set; }

    public int DeliveryId { get; set; }
    public Delivery? Delivery { get; set; }

    [Required(ErrorMessage = "Please choose a vehicle.")]
    [Display(Name = "Vehicle")]
    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }

    [Required(ErrorMessage = "Please choose a driver.")]
    [Display(Name = "Driver")]
    public int DriverId { get; set; }
    public Driver? Driver { get; set; }

    [Display(Name = "Assigned by")]
    public string AssignedByUserId { get; set; } = string.Empty;
    public ApplicationUser? AssignedByUser { get; set; }

    [Display(Name = "Assigned at")]
    public DateTime AssignedAt { get; set; }

    [Display(Name = "Started at")]
    public DateTime? StartedAt { get; set; }

    [Display(Name = "Completed at")]
    public DateTime? CompletedAt { get; set; }

    public AssignmentStatus Status { get; set; }

    /// <summary>Why the assignment was created, changed or cancelled (free note, max 300 characters).</summary>
    [StringLength(300)]
    [Display(Name = "Reason")]
    public string? Reason { get; set; }
}
