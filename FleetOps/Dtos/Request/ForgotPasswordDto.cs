using System.ComponentModel.DataAnnotations;

namespace FleetOps.Dtos.Request;

public class ForgotPasswordDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}
