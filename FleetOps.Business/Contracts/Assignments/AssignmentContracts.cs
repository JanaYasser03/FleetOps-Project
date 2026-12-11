using System.ComponentModel.DataAnnotations;
using FleetOps.Models;

namespace FleetOps.Contracts.Assignments;

public class AssignmentDto
{
    public int AssignmentId { get; set; }
    public int DeliveryId { get; set; }
    public DateTime? DeliveryScheduledDate { get; set; }
    public int VehicleId { get; set; }
    public string? VehiclePlateNumber { get; set; }
    public int DriverId { get; set; }
    public string? DriverName { get; set; }
    public string AssignedByUserId { get; set; } = string.Empty;
    public DateTime AssignedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public AssignmentStatus Status { get; set; }
}

public class CreateAssignmentDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose the delivery to assign.")]
    public int DeliveryId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose a vehicle.")]
    public int VehicleId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose a driver.")]
    public int DriverId { get; set; }
}

public class UpdateAssignmentDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose a vehicle.")]
    public int VehicleId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose a driver.")]
    public int DriverId { get; set; }
}
