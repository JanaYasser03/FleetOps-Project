using FleetOps.Models;

namespace FleetOps.Helpers;

/// <summary>
/// Picks the CSS class of the coloured status pill (see .status in fleetops.css / fleet.css)
/// so the views do not need their own if/else blocks.
/// </summary>
public static class StatusStyle
{
    public static string For(VehicleStatus status) => status switch
    {
        VehicleStatus.Available => "done",
        VehicleStatus.Assigned => "progress",
        VehicleStatus.UnderMaintenance => "pending",
        _ => "muted"
    };

    public static string For(EmploymentStatus status) => status switch
    {
        EmploymentStatus.Active => "done",
        EmploymentStatus.OnLeave => "pending",
        _ => "muted"
    };

    public static string For(ShiftStatus status) => status switch
    {
        ShiftStatus.Scheduled => "pending",
        ShiftStatus.InProgress => "progress",
        ShiftStatus.Completed => "done",
        _ => "muted"
    };
    public static string For(MaintenanceStatus status) => status switch
    {
        MaintenanceStatus.Scheduled => "pending",
        MaintenanceStatus.InProgress => "progress",
        MaintenanceStatus.Completed => "done",
        _ => "muted"
    };
}
