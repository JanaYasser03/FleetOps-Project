using System.ComponentModel.DataAnnotations;
using FleetOps.Models;

namespace FleetOps.Contracts.Routes;

/// <summary>One stop on a route, as the API returns it.</summary>
public class RouteStopDto
{
    public int RouteStopId { get; set; }
    public int StopOrder { get; set; }
    public string Location { get; set; } = string.Empty;
    public StopType StopType { get; set; }
    public DateTime? EstimatedArrival { get; set; }
}

/// <summary>A route with its stops, as the API returns it.</summary>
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

/// <summary>What the client sends to create a route.</summary>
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

    [Range(0, 10080, ErrorMessage = "Estimated minutes must be between 0 and 10080 (one week).")]
    public int EstimatedMinutes { get; set; }
}

/// <summary>What the client sends to change an existing route.</summary>
public class UpdateRouteDto
{
    [Required, StringLength(300)]
    public string StartLocation { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string EndLocation { get; set; } = string.Empty;

    [Range(0, 99999999.99)]
    public decimal EstimatedDistance { get; set; }

    [Range(0, 10080)]
    public int EstimatedMinutes { get; set; }

    public RouteStatus RouteStatus { get; set; }
}

/// <summary>What the client sends to add a stop to a route.</summary>
public class AddRouteStopDto
{
    [Required, StringLength(300)]
    public string Location { get; set; } = string.Empty;

    public StopType StopType { get; set; }

    public DateTime? EstimatedArrival { get; set; }
}
