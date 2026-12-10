using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public class Customer
{
    public string? ApplicationUserId { get; set; }
    public ApplicationUser? ApplicationUser { get; set; }
    public int CustomerId { get; set; }

    [Required(ErrorMessage = "Please enter the customer name.")]
    [StringLength(150)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a phone number.")]
    [Phone]
    [StringLength(30)]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [EmailAddress]
    [StringLength(256)]
    public string? Email { get; set; }

    [Required(ErrorMessage = "Please enter the address.")]
    [StringLength(300)]
    [Display(Name = "Address")]
    public string Address { get; set; } = string.Empty;

    /// <summary>
    /// Login account of this customer (null until linked).
    /// Used by the customer dashboard.
    /// </summary>
    [StringLength(450)]
    [Display(Name = "User account")]
    public string? UserId { get; set; }

    public ApplicationUser? User { get; set; }

    [Display(Name = "Created at")]
    public DateTime CreatedAt { get; set; }

    public ICollection<Delivery> Deliveries { get; set; }
        = new List<Delivery>();
}
