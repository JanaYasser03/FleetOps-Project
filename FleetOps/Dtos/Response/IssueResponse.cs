using FleetOps.Models;

namespace FleetOps.Dtos.Response;

public class IssueResponse
{
    public int ComplaintId { get; set; }
    public string? VehiclePlate { get; set; }
    public string? DriverName { get; set; }
    public string IssueType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? ResolutionNotes { get; set; }
    public DateTime CreatedAt { get; set; }

    public static IssueResponse From(DriverComplaint c) => new()
    {
        ComplaintId = c.ComplaintId,
        VehiclePlate = c.Vehicle?.PlateNumber,
        DriverName = c.Driver?.FullName,
        IssueType = c.IssueType.ToString(),
        Severity = c.Severity.ToString(),
        Description = c.Description,
        Status = c.Status.ToString(),
        ResolutionNotes = c.ResolutionNotes,
        CreatedAt = c.CreatedAt
    };
}
