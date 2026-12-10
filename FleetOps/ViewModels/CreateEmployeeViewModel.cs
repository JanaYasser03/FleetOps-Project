using System.ComponentModel.DataAnnotations;
using FleetOps.Security;

namespace FleetOps.ViewModels;

public class CreateEmployeeViewModel : IValidatableObject
{
    [Required, StringLength(150)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    [Display(Name = "Temporary password")]
    public string Password { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Employee role")]
    public string SelectedRole { get; set; } = string.Empty;

    // Driver-only fields
    [Phone, StringLength(30)]
    [Display(Name = "Phone number")]
    public string? PhoneNumber { get; set; }

    [StringLength(80)]
    [Display(Name = "Licence number")]
    public string? LicenseNumber { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Licence expiry date")]
    public DateOnly? LicenseExpiryDate { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (SelectedRole != FleetRoles.Driver)
            yield break;

        if (string.IsNullOrWhiteSpace(PhoneNumber))
            yield return new ValidationResult(
                "Phone number is required for drivers.",
                new[] { nameof(PhoneNumber) });

        if (string.IsNullOrWhiteSpace(LicenseNumber))
            yield return new ValidationResult(
                "Licence number is required for drivers.",
                new[] { nameof(LicenseNumber) });

        if (LicenseExpiryDate is null)
            yield return new ValidationResult(
                "Licence expiry date is required for drivers.",
                new[] { nameof(LicenseExpiryDate) });
    }
}
