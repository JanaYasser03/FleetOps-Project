using FleetOps.Models;
using System.ComponentModel.DataAnnotations;

namespace FleetOps.Dtos.Request;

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
