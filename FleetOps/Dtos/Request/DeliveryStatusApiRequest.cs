using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Request;

public class DeliveryStatusApiRequest
{
    public DeliveryStatus Status { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
