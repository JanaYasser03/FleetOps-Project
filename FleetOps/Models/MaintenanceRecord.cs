using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public class MaintenanceRecord : IValidatableObject
{
    public int MaintenanceId { get; set; }

    [Display(Name = "Vehicle")]
    [Range(1, int.MaxValue, ErrorMessage = "Please choose a vehicle.")]
    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }

    [Display(Name = "Provider")]
    [Range(1, int.MaxValue, ErrorMessage = "Please choose a provider.")]
    public int MaintenanceProviderId { get; set; }
    public MaintenanceProvider? MaintenanceProvider { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Maintenance type")]
    public string MaintenanceType { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Description { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Scheduled date")]
    public DateOnly ScheduledDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Completed date")]
    public DateOnly? CompletedDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Next maintenance date")]
    public DateOnly? NextMaintenanceDate { get; set; }

    [Range(0, 99999999.99, ErrorMessage = "Cost cannot be negative.")]
    public decimal Cost { get; set; }

    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Scheduled;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CompletedDate.HasValue && CompletedDate.Value < ScheduledDate)
        {
            yield return new ValidationResult(
                "Completed date must be on or after the scheduled date.",
                new[] { nameof(CompletedDate) });
        }

        if (NextMaintenanceDate.HasValue && NextMaintenanceDate.Value <= ScheduledDate)
        {
            yield return new ValidationResult(
                "Next maintenance date must be after the scheduled date.",
                new[] { nameof(NextMaintenanceDate) });
        }
    }
}