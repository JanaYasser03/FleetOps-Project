using FleetOps.Models;
using System.ComponentModel.DataAnnotations;

namespace FleetOps.ViewModels;

public class CustomerPaymentViewModel
{
    public int DeliveryId { get; set; }

    public decimal Amount { get; set; }

    [Required]
    [EnumDataType(typeof(PaymentMethod))]
    [Display(Name = "Payment Method")]
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
}
