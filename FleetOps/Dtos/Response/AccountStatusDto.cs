namespace FleetOps.Dtos.Response;

public class AccountStatusDto
{
    public bool IsAuthenticated { get; set; }
    public string? UserId { get; set; }
    public string? Email { get; set; }
    public string? FullName { get; set; }
    public bool MustChangePassword { get; set; }
    public IList<string> Roles { get; set; } = new List<string>();
}
