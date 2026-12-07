using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public class DeliveryItem
{
    public int DeliveryItemId { get; set; }

    public int DeliveryId { get; set; }
    public Delivery? Delivery { get; set; }

    [Required, StringLength(150)]
    [Display(Name = "Item name")]
    public string ItemName { get; set; } = string.Empty;

    [Range(1, 100000, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; } = 1;

    [Range(0, 99999999.999, ErrorMessage = "Unit weight cannot be negative.")]
    [Display(Name = "Unit weight (kg)")]
    public decimal UnitWeight { get; set; }

    [Range(0, 99999999.99)]
    public decimal? Length { get; set; }

    [Range(0, 99999999.99)]
    public decimal? Width { get; set; }

    [Range(0, 99999999.99)]
    public decimal? Height { get; set; }
}
