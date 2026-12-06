using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public class Route
{
    public int RouteId { get; set; }

    public int DeliveryId { get; set; }
    public Delivery? Delivery { get; set; }

    [Required, StringLength(300)]
    [Display(Name = "Start location")]
    public string StartLocation { get; set; } = string.Empty;

    [Required, StringLength(300)]
    [Display(Name = "End location")]
    public string EndLocation { get; set; } = string.Empty;

    [Range(0, 99999999.99, ErrorMessage = "Distance cannot be negative.")]
    [Display(Name = "Estimated distance (km)")]
    public decimal EstimatedDistance { get; set; }

    [Display(Name = "Estimated duration")]
    public TimeSpan EstimatedDuration { get; set; }

    [Display(Name = "Route status")]
    public RouteStatus RouteStatus { get; set; }

    [Display(Name = "Created at")]
    public DateTime CreatedAt { get; set; }

    public ICollection<RouteStop> Stops { get; set; } = new List<RouteStop>();
}
