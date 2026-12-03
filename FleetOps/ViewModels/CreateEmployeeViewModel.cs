using System.ComponentModel.DataAnnotations;

namespace FleetOps.ViewModels;

public class CreateEmployeeViewModel
{
    [Required]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string SelectedRole { get; set; } = string.Empty;
}
