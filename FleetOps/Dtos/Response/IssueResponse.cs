using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class IssueResponse
{
    public int ComplaintId { get; set; }
    public string? VehiclePlate { get; set; }
    public string IssueType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public static IssueResponse From(DriverComplaint c) => new()
    {
        ComplaintId = c.ComplaintId,
        VehiclePlate = c.Vehicle?.PlateNumber,
        IssueType = c.IssueType.ToString(),
        Severity = c.Severity.ToString(),
        Description = c.Description,
        Status = c.Status.ToString(),
        CreatedAt = c.CreatedAt
    };
}
