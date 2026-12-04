using FleetOps.Models;

namespace FleetOps.Helpers;

/// Picks the CSS class of the coloured status pill for the delivery feature (same classes as StatusStyle).
public static class DeliveryStatusStyle
{
    public static string For(DeliveryStatus status) => status switch
    {
        DeliveryStatus.Pending => "pending",
        DeliveryStatus.Assigned => "pending",
        DeliveryStatus.InTransit => "progress",
        DeliveryStatus.Delivered => "done",
        _ => "muted"
    };

    public static string For(AssignmentStatus status) => status switch
    {
        AssignmentStatus.Assigned => "pending",
        AssignmentStatus.InProgress => "progress",
        AssignmentStatus.Completed => "done",
        _ => "muted"
    };

    public static string For(RouteStatus status) => status switch
    {
        RouteStatus.Planned => "pending",
        RouteStatus.InProgress => "progress",
        RouteStatus.Completed => "done",
        _ => "muted"
    };
}


