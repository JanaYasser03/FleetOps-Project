using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

// One scheduled or completed maintenance job for one vehicle, done by one provider.
public class MaintenanceRecord : IValidatableObject
{
    public int MaintenanceRecordId { get; set; }

    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }

    [Display(Name = "Service provider")]
    public int ProviderId { get; set; }
    public MaintenanceProvider? Provider { get; set; }

    [Display(Name = "Maintenance type")]
    public MaintenanceType MaintenanceType { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Scheduled date")]
    public DateOnly ScheduledDate { get; set; }

    // Empty until the work is finished.
    [DataType(DataType.Date)]
    [Display(Name = "Completion date")]
    public DateOnly? CompletionDate { get; set; }

    [Range(0, 99999999.99, ErrorMessage = "Cost cannot be negative.")]
    [DataType(DataType.Currency)]
    public decimal Cost { get; set; }

    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Scheduled;

    [Display(Name = "Created at")]
    public DateTime CreatedAt { get; set; }

    // Read-only helpers (no setter, so EF Core does not create columns for them).
    public bool IsOpen => Status == MaintenanceStatus.Scheduled || Status == MaintenanceStatus.InProgress;

    public bool IsOverdue => IsOpen && ScheduledDate < FleetRules.Today;

    // "Due soon" uses the same warning window as vehicle documents.
    public bool IsDueSoon =>
        Status == MaintenanceStatus.Scheduled &&
        !IsOverdue &&
        ScheduledDate <= FleetRules.Today.AddDays(FleetRules.ExpiryWarningDays);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Status == MaintenanceStatus.Completed && CompletionDate == null)
        {
            yield return new ValidationResult(
                "Enter the completion date for a completed maintenance record.",
                new[] { nameof(CompletionDate) });
        }

        if (CompletionDate != null && CompletionDate < ScheduledDate)
        {
            yield return new ValidationResult(
                "Completion date must be on or after the scheduled date.",
                new[] { nameof(CompletionDate) });
        }
    }
}