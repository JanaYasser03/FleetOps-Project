using System.ComponentModel.DataAnnotations;

namespace FleetOps.Dtos.Request;

public class UpdateAssignmentDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose a vehicle.")]
    public int VehicleId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose a driver.")]
    public int DriverId { get; set; }

    [StringLength(300)]
    public string? Reason { get; set; }
}
