using Microsoft.AspNetCore.Identity;

namespace FleetOps.Models
{
    public class ApplicationUser : IdentityUser
    {   
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool MustChangePassword { get; set; }

        public AccountType AccountType { get; set; } = AccountType.Staff;
    }
}
