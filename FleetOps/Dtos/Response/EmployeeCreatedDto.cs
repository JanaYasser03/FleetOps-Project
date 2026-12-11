namespace FleetOps.Dtos.Response;

public class EmployeeCreatedDto
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;

    /// <summary>Shown only in this response. Give it to the employee; they must change it at first login.</summary>
    public string TemporaryPassword { get; set; } = string.Empty;
}
