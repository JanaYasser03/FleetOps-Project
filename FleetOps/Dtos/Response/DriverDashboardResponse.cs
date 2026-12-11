using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class DriverDashboardResponse
{
    public string DriverName { get; set; } = string.Empty;
    public DateTime Today { get; set; }
    public string EmploymentStatus { get; set; } = string.Empty;
    public int TodayCount { get; set; }
    public int CompletedToday { get; set; }
    public int Remaining { get; set; }
    public ShiftResponse? TodayShift { get; set; }
    public DriverDeliveryResponse? Current { get; set; }
    public List<DriverDeliveryResponse> TodayDeliveries { get; set; } = new();
    public VehicleResponse? Vehicle { get; set; }
    public List<ShiftResponse> Shifts { get; set; } = new();
    public string LicenseNumber { get; set; } = string.Empty;
    public DateOnly LicenseExpiry { get; set; }
    public int? LicenseDaysLeft { get; set; }
    /// <summary>"Expired", "ExpiringSoon" or null.</summary>
    public string? LicenseWarning { get; set; }
    public List<DriverDeliveryResponse> History { get; set; } = new();
}
