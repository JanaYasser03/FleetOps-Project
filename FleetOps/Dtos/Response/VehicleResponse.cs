using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class VehicleResponse
{
    public string Plate { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public decimal CapacityKg { get; set; }
    public string Status { get; set; } = string.Empty;
}
