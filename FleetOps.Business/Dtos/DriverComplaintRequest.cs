using System.ComponentModel.DataAnnotations;
using FleetOps.Models;

namespace FleetOps.Business.Dtos;

/// <summary>A driver's report about one of their own vehicles.</summary>
public class DriverComplaintRequest
{
    [Required(ErrorMessage = "Please choose the vehicle.")]
    [Display(Name = "Vehicle")]
    public int? VehicleId { get; set; }

    // Optional: which of the driver's deliveries this report is about.
    [Display(Name = "Delivery (optional)")]
    public int? DeliveryId { get; set; }

    [Display(Name = "Issue type")]
    public VehicleIssueType IssueType { get; set; }

    public ComplaintSeverity Severity { get; set; } = ComplaintSeverity.Medium;

    [Required(ErrorMessage = "Please describe the problem.")]
    [StringLength(1000, MinimumLength = 10, ErrorMessage = "Please write at least 10 characters.")]
    public string Description { get; set; } = string.Empty;
}
