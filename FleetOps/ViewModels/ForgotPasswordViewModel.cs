using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models.ViewModels;

public class ForgotPasswordViewModel
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
}
