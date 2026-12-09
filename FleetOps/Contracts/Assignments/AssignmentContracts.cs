using System.ComponentModel.DataAnnotations;
using FleetOps.Models;

namespace FleetOps.Contracts.Assignments;

/// <summary>One delivery assignment, as the API returns it.</summary>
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

/// <summary>
/// What the client sends to assign a vehicle and a driver to a delivery. The delivery
/// must be Pending, and both must pass the same availability rules as the web page.
/// </summary>
public class CreateAssignmentDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose the delivery to assign.")]
    public int DeliveryId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose a vehicle.")]
    public int VehicleId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Choose a driver.")]
    public int DriverId { get; set; }
}
