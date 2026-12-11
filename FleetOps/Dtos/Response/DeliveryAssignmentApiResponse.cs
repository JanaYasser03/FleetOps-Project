using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class DeliveryAssignmentApiResponse
{
    public int AssignmentId { get; set; }
    public int VehicleId { get; set; }
    public string? VehiclePlate { get; set; }
    public int DriverId { get; set; }
    public string? DriverName { get; set; }
    public AssignmentStatus Status { get; set; }
    public DateTime AssignedAt { get; set; }
}
