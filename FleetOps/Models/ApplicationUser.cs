using Microsoft.AspNetCore.Identity;

namespace FleetOps.Models
{
    public class ApplicationUser : IdentityUser
    {   
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Staff, Driver or Customer. Decides which dashboard the account lands on after
        /// login. Existing accounts are Staff, which is also the default for new ones.
        /// </summary>
        public AccountType AccountType { get; set; } = AccountType.Staff;
    }
}
