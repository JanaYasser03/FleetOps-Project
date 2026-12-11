using FleetOps.Models;
using System.ComponentModel.DataAnnotations;

namespace FleetOps.Dtos.Request;

public class DriverCreateRequest
{
    public string? ApplicationUserId { get; set; }

    [Required, StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }

    [Required, StringLength(80)]
    public string LicenseNumber { get; set; } = string.Empty;

    public DateOnly LicenseExpiryDate { get; set; }

    public EmploymentStatus EmploymentStatus { get; set; } = EmploymentStatus.Active;

    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    public string? Password { get; set; }
}
