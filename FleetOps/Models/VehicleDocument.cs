using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public class VehicleDocument : IValidatableObject
{
    public int DocumentId { get; set; }

    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }

    [Display(Name = "Document type")]
    public DocumentType DocumentType { get; set; }

    [Required, StringLength(100)]
    [Display(Name = "Document number")]
    public string DocumentNumber { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Issue date")]
    public DateOnly IssueDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Expiry date")]
    public DateOnly ExpiryDate { get; set; }

    // Optional: a file path, link or note that points to the scanned document.
    [StringLength(500)]
    [Display(Name = "Reference (file or link)")]
    public string? DocumentReference { get; set; }

    // Read-only helpers (no setter, so EF Core does not create columns for them).
    public bool IsExpired => ExpiryDate < FleetRules.Today;

    public bool IsExpiringSoon =>
        !IsExpired && ExpiryDate <= FleetRules.Today.AddDays(FleetRules.ExpiryWarningDays);

    // Rule from the ERD: ExpiryDate >= IssueDate.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ExpiryDate < IssueDate)
        {
            yield return new ValidationResult(
                "Expiry date must be on or after the issue date.",
                new[] { nameof(ExpiryDate) });
        }
    }
}
