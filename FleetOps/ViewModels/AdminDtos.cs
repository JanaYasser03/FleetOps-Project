using System.ComponentModel.DataAnnotations;

namespace FleetOps.ViewModels;

public class AdminUserDto
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; }
    public bool MustChangePassword { get; set; }
    public IList<string> Roles { get; set; } = new List<string>();
}

public class AdminUpdateUserDto
{
    [Required, StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Phone, StringLength(30)]
    public string? PhoneNumber { get; set; }
}

public class SetStatusDto
{
    public bool IsActive { get; set; }
}

public class EmployeeCreatedDto
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;

    /// <summary>Shown only in this response. Give it to the employee; they must change it at first login.</summary>
    public string TemporaryPassword { get; set; } = string.Empty;
}