using FleetOps.Models;

namespace FleetOps.ViewModels;

public class ProfileViewModel
{
    public ApplicationUser User { get; set; } = null!;
    public IList<string> Roles { get; set; } = new List<string>();
    public Driver? DriverProfile { get; set; }
    public Customer? CustomerProfile { get; set; }
}
