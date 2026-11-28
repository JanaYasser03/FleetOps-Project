using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public class Driver
{
    public int DriverId { get; set; }

    // Every driver is linked to one login account (ApplicationUser, created by the Identity setup).
    [Required(ErrorMessage = "Please choose the user account for this driver.")]
    [Display(Name = "User account")]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, StringLength(150)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }

    [Required, StringLength(80)]
    [Display(Name = "Licence number")]
    public string LicenseNumber { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Licence expiry date")]
    public DateOnly LicenseExpiryDate { get; set; }

    [Display(Name = "Employment status")]
    public EmploymentStatus EmploymentStatus { get; set; } = EmploymentStatus.Active;

    public DateTime CreatedAt { get; set; }

    public ICollection<DriverShift> Shifts { get; set; } = new List<DriverShift>();

    // Read-only helpers (not stored in the database).
    public bool IsLicenseExpired => LicenseExpiryDate < FleetRules.Today;

    public bool IsLicenseExpiringSoon =>
        !IsLicenseExpired && LicenseExpiryDate <= FleetRules.Today.AddDays(FleetRules.ExpiryWarningDays);
}
