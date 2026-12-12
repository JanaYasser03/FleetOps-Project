using FleetOps.Models;

namespace FleetOps.Dtos.Response;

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
    public string? Reason { get; set; }
}
