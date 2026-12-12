using FleetOps.Models;
using System.ComponentModel.DataAnnotations;

namespace FleetOps.Dtos.Request;

public class ComplaintStatusRequest
{
    public ComplaintStatus Status { get; set; }

    /// <summary>What was done about the issue. Left empty, the notes already stored are kept.</summary>
    [StringLength(1000)]
    public string? ResolutionNotes { get; set; }
}
