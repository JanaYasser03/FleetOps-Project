using System.ComponentModel.DataAnnotations;

namespace FleetOps.Dtos.Request;

public class AdminUpdateUserDto
{
    [Required, StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    public string? PhoneNumber { get; set; }
}
