using FleetOps.Models;

namespace FleetOps.Helpers;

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

}

