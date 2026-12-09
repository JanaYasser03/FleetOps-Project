using System.ComponentModel.DataAnnotations;
using FleetOps.Models;

namespace FleetOps.Contracts.Routes;

public class RouteStopDto
{
    public int RouteStopId { get; set; }
    public int StopOrder { get; set; }
    public string Location { get; set; } = string.Empty;
    public StopType StopType { get; set; }
    public DateTime? EstimatedArrival { get; set; }
}

public class RouteDto
{
    public int RouteId { get; set; }
    public int DeliveryId { get; set; }
    public string StartLocation { get; set; } = string.Empty;
    public string EndLocation { get; set; } = string.Empty;
    public decimal EstimatedDistance { get; set; }
    public int EstimatedMinutes { get; set; }
    public RouteStatus RouteStatus { get; set; }
    public DateTime CreatedAt { get; set; }
    public int StopCount { get; set; }
    public List<RouteStopDto> Stops { get; set; } = new();
}

public class CreateRouteDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose the delivery this route belongs to.")]
    public int DeliveryId { get; set; }

    [Required, StringLength(300)]
    public string StartLocation { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string EndLocation { get; set; } = string.Empty;

    [Range(0, 99999999.99, ErrorMessage = "Distance cannot be negative.")]
    public decimal EstimatedDistance { get; set; }

    [Range(0, 1439, ErrorMessage = "Estimated minutes must be between 0 and 1439 (23 hours 59 minutes), because a route cannot last 24 hours or more.")]
    public int EstimatedMinutes { get; set; }
}

public class UpdateRouteDto
{
    [Required, StringLength(300)]
    public string StartLocation { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string EndLocation { get; set; } = string.Empty;

    [Range(0, 99999999.99)]
    public decimal EstimatedDistance { get; set; }

    [Range(0, 1439, ErrorMessage = "Estimated minutes must be between 0 and 1439 (23 hours 59 minutes), because a route cannot last 24 hours or more.")]
    public int EstimatedMinutes { get; set; }

    public RouteStatus RouteStatus { get; set; }
}

public class AddRouteStopDto
{
    [Required, StringLength(300)]
    public string Location { get; set; } = string.Empty;

    public StopType StopType { get; set; }

    public DateTime? EstimatedArrival { get; set; }
}
