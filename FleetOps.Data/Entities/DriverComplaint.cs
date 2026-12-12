using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public enum VehicleIssueType
{
    Engine,
    Brakes,
    Tyres,
    Electrical,
    [Display(Name = "Body damage")] BodyDamage,
    Cleanliness,
    Other
}

public enum ComplaintSeverity
{
    Low,
    Medium,
    High,
    [Display(Name = "Unsafe to drive")] Critical
}

public enum ComplaintStatus
{
    Open,
    [Display(Name = "In review")] InReview,
    Resolved,
    Dismissed
}

/// <summary>A driver's report about a problem with a vehicle.</summary>
public class DriverComplaint
{
    public int ComplaintId { get; set; }

    public int DriverId { get; set; }
    public Driver? Driver { get; set; }

    [Required(ErrorMessage = "Please choose the vehicle.")]
    [Display(Name = "Vehicle")]
    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }

    // Optional: the delivery the driver was on when the problem appeared.
    [Display(Name = "Delivery")]
    public int? DeliveryId { get; set; }
    public Delivery? Delivery { get; set; }

    [Display(Name = "Issue type")]
    public VehicleIssueType IssueType { get; set; }

    public ComplaintSeverity Severity { get; set; } = ComplaintSeverity.Medium;

    [Required(ErrorMessage = "Please describe the problem."), StringLength(1000, MinimumLength = 10,
        ErrorMessage = "Please write at least 10 characters.")]
    public string Description { get; set; } = string.Empty;

    public ComplaintStatus Status { get; set; } = ComplaintStatus.Open;

    // What the office did about it. Kept when the status changes without new notes.
    [StringLength(1000)]
    [Display(Name = "Resolution notes")]
    public string? ResolutionNotes { get; set; }

    [Display(Name = "Reported at")]
    public DateTime CreatedAt { get; set; }
}
