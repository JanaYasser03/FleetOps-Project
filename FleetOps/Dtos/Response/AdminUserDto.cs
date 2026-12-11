namespace FleetOps.Dtos.Response;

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
