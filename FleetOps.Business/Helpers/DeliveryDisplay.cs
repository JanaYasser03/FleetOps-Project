using FleetOps.Models;

namespace FleetOps.Helpers;

/// <summary>Small display helpers shared by the customer and driver dashboards.</summary>
public static class DeliveryDisplay
{
    /// <summary>Delivery number shown to people, e.g. DL-0042.</summary>
    public static string Number(int deliveryId) => $"DL-{deliveryId:D4}";

    /// <summary>Position of a status in the customer progress bar (Pending, Assigned, In transit, Delivered).</summary>
    public static int Step(DeliveryStatus status) => status switch
    {
        DeliveryStatus.Pending => 0,
        DeliveryStatus.Assigned => 1,
        DeliveryStatus.InTransit => 2,
        DeliveryStatus.Delivered => 3,
        _ => 0
    };

    public static string Chip(ComplaintStatus status) => status switch
    {
        ComplaintStatus.Open => "pending",
        ComplaintStatus.InReview => "progress",
        ComplaintStatus.Resolved => "done",
        _ => "muted"
    };

    public static string Chip(DeliveryPriority priority) => priority switch
    {
        DeliveryPriority.Urgent => "expired",
        DeliveryPriority.High => "yellow",
        _ => ""
    };
}
