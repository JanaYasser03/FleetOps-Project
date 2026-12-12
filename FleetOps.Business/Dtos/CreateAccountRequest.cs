using System.ComponentModel.DataAnnotations;
using FleetOps.Security;

namespace FleetOps.Business.Dtos;

/// <summary>The body of the create-account request: staff, driver or customer.</summary>
public class CreateAccountRequest : IValidatableObject
{
    [Required, StringLength(150)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    [Required]
    [Display(Name = "Employee role")]
    public string SelectedRole { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required."), Phone, StringLength(30)]
    [Display(Name = "Phone number")]
    public string? PhoneNumber { get; set; }

    [StringLength(80)]
    [Display(Name = "Licence number")]
    public string? LicenseNumber { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Licence expiry date")]
    public DateOnly? LicenseExpiryDate { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (SelectedRole == FleetRoles.Customer)
        {
            if (string.IsNullOrWhiteSpace(Address))
                yield return new ValidationResult("Address is required for a customer.", new[] { nameof(Address) });
            yield break;
        }

        if (SelectedRole != FleetRoles.Driver) yield break;

        if (string.IsNullOrWhiteSpace(LicenseNumber))
            yield return new ValidationResult("Licence number is required for drivers.", new[] { nameof(LicenseNumber) });

        if (LicenseExpiryDate is null)
            yield return new ValidationResult("Licence expiry date is required for drivers.", new[] { nameof(LicenseExpiryDate) });
    }
}
