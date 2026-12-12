using FleetOps.Models;

namespace FleetOps.Business.Dtos;

/// <summary>What the driver portal dashboard shows for one driver.</summary>
public class DriverPortalDashboard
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
