using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class ItemResponse
{
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal WeightKg { get; set; }
}
