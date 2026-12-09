using System.ComponentModel.DataAnnotations;
using FleetOps.Models;

namespace FleetOps.Contracts.VehicleDocuments;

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

public class CreateVehicleDocumentDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Choose the vehicle this document belongs to.")]
    public int VehicleId { get; set; }

    public DocumentType DocumentType { get; set; }

    [Required, StringLength(100)]
    public string DocumentNumber { get; set; } = string.Empty;

    public DateOnly IssueDate { get; set; }

    public DateOnly ExpiryDate { get; set; }

    [StringLength(500)]
    public string? DocumentReference { get; set; }
}

public class UpdateVehicleDocumentDto
{
    public DocumentType DocumentType { get; set; }

    [Required, StringLength(100)]
    public string DocumentNumber { get; set; } = string.Empty;

    public DateOnly IssueDate { get; set; }

    public DateOnly ExpiryDate { get; set; }

    [StringLength(500)]
    public string? DocumentReference { get; set; }
}
