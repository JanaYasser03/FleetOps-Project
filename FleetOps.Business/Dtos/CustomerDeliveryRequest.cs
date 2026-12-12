using System.ComponentModel.DataAnnotations;
using FleetOps.Models;

namespace FleetOps.Business.Dtos;

/// <summary>A customer's own delivery request, and the body used when they edit a pending one.</summary>
public class CustomerDeliveryRequest
{
    [Required, StringLength(300)]
    [Display(Name = "Pickup address")]
    public string PickupAddress { get; set; } = string.Empty;

    [Required, StringLength(300)]
    [Display(Name = "Drop-off address")]
    public string DeliveryAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please choose the pickup date and time.")]
    [Display(Name = "Pickup date and time")]
    public DateTime? ScheduledDate { get; set; }

    public DeliveryPriority Priority { get; set; } = DeliveryPriority.Normal;

    [Required(ErrorMessage = "Please choose the governorate.")]
    [StringLength(60)]
    [Display(Name = "Governorate")]
    public string Governorate { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please say what we are delivering."), StringLength(150)]
    [Display(Name = "What are we delivering?")]
    public string ItemName { get; set; } = string.Empty;

    [Range(1, 100000, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; } = 1;

    [Range(0.01, 99999999.99, ErrorMessage = "Total weight must be greater than 0.")]
    [Display(Name = "Total weight (kg)")]
    public decimal? TotalWeight { get; set; }
}
