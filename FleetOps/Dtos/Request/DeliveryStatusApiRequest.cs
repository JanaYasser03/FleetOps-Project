using FleetOps.Models;
using System.ComponentModel.DataAnnotations;

namespace FleetOps.Dtos.Request;

public class DeliveryStatusApiRequest
{
    public DeliveryStatus Status { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
