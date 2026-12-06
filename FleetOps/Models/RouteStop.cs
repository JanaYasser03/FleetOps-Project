using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public class RouteStop
{
    public int RouteStopId { get; set; }

    public int RouteId { get; set; }
    public Route? Route { get; set; }

    [Range(1, 1000, ErrorMessage = "Stop order must be 1 or more.")]
    [Display(Name = "Stop order")]
    public int StopOrder { get; set; }

    [Required, StringLength(300)]
    public string Location { get; set; } = string.Empty;

    [Display(Name = "Stop type")]
    public StopType StopType { get; set; }

    [Display(Name = "Estimated arrival")]
    public DateTime? EstimatedArrival { get; set; }
}
