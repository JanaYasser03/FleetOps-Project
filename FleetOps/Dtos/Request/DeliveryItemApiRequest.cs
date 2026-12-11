using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Request;

public class DeliveryItemApiRequest
{
    [Required, StringLength(150)]
    public string ItemName { get; set; } = string.Empty;

    [Range(1, 100000, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; } = 1;

    [Range(0, 99999999.999, ErrorMessage = "Unit weight cannot be negative.")]
    public decimal UnitWeight { get; set; }
}
