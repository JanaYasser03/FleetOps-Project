using System.ComponentModel.DataAnnotations;
using FleetOps.Models;

namespace FleetOps.ViewModels;

// ---------------- Customer ----------------

public class CustomerDashboardViewModel
{
    public Customer Customer { get; set; } = null!;
    public int Active { get; set; }
    public int Delivered { get; set; }
    public int Cancelled { get; set; }
    public int Total { get; set; }

    /// <summary>The latest delivery that is still Pending, Assigned or In transit.</summary>
    public Delivery? Current { get; set; }
    public DeliveryAssignment? CurrentAssignment { get; set; }

    public List<Delivery> Recent { get; set; } = new();
}

public class ConfirmRequestViewModel
{
    /// <summary>The request the customer just filled in, shown back to them before paying.</summary>
    public RequestDeliveryViewModel Request { get; set; } = new();

    /// <summary>Price of the chosen governorate, from the GovernoratePrices configuration.</summary>
    public decimal Price { get; set; }

    /// <summary>How the customer pays.</summary>
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
}

public class RequestDeliveryViewModel
{
    [Required, StringLength(300)]
    [Display(Name = "Pickup address")]
    public string PickupAddress { get; set; } = string.Empty;

    [Required, StringLength(300)]
    [Display(Name = "Drop-off address")]
    public string DeliveryAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please choose the pickup date and time.")]
    [Display(Name = "Pickup date and time")]
    public DateTime? ScheduledDate { get; set; }

    public DeliveryPriority Priority { get; set; } = DeliveryPriority.Normal;

    [Required(ErrorMessage = "Please choose the governorate.")]
    [StringLength(60)]
    [Display(Name = "Governorate")]
    public string Governorate { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please say what we are delivering."), StringLength(150)]
    [Display(Name = "What are we delivering?")]
    public string ItemName { get; set; } = string.Empty;

    [Range(1, 100000, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; } = 1;

    [Range(0.01, 99999999.99, ErrorMessage = "Total weight must be greater than 0.")]
    [Display(Name = "Total weight (kg)")]
    public decimal? TotalWeight { get; set; }
}

// ---------------- Driver ----------------

public class DriverDashboardViewModel
{
    public Driver Driver { get; set; } = null!;
    public DateTime Today { get; set; }

    public int TodayCount { get; set; }
    public int CompletedToday { get; set; }
    public int Remaining { get; set; }
    public DriverShift? TodayShift { get; set; }

    public DeliveryAssignment? Current { get; set; }
    public List<DeliveryAssignment> TodayList { get; set; } = new();
    public Vehicle? Vehicle { get; set; }
    public List<DriverShift> Shifts { get; set; } = new();
    public List<DeliveryAssignment> History { get; set; } = new();
    public int? LicenseDaysLeft { get; set; }
}

public class DriverComplaintViewModel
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
