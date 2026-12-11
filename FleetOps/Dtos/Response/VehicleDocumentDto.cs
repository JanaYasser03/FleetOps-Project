using FleetOps.Models;

namespace FleetOps.Dtos.Response;

public class VehicleDocumentDto
{
    public int DocumentId { get; set; }
    public int VehicleId { get; set; }
    public string? VehiclePlateNumber { get; set; }
    public DocumentType DocumentType { get; set; }
    public string DocumentNumber { get; set; } = string.Empty;
    public DateOnly IssueDate { get; set; }
    public DateOnly ExpiryDate { get; set; }
    public string? DocumentReference { get; set; }
    public bool IsExpired { get; set; }
    public bool IsExpiringSoon { get; set; }
}
