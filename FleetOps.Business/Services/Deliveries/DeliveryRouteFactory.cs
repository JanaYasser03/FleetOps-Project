using FleetOps.Models;

namespace FleetOps.Services.Deliveries;

/// <summary>
/// Builds the route every delivery starts with: the pickup address as the first stop and the
/// drop-off address as the second, status Planned.
///
/// No distance and no duration are invented here. The app has no source for them at creation
/// time, and Route.EstimatedDistance / EstimatedDuration are not nullable columns, so they are
/// left at zero and the views show "-" instead of a number. Staff can fill them in on the route
/// page when they know them.
/// </summary>
public static class DeliveryRouteFactory
{
    public static Route CreateFor(Delivery delivery)
    {
        var route = new Route
        {
            StartLocation = delivery.PickupAddress,
            EndLocation = delivery.DeliveryAddress,
            RouteStatus = RouteStatus.Planned,
            CreatedAt = DateTime.UtcNow,
            EstimatedDistance = 0m,
            EstimatedDuration = TimeSpan.Zero
        };

        route.Stops.Add(new RouteStop
        {
            StopOrder = 1,
            Location = delivery.PickupAddress,
            StopType = StopType.Pickup
        });

        route.Stops.Add(new RouteStop
        {
            StopOrder = 2,
            Location = delivery.DeliveryAddress,
            StopType = StopType.Dropoff
        });

        return route;
    }
}
