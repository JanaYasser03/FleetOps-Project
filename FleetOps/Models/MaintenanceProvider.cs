using System.ComponentModel.DataAnnotations;
namespace FleetOps.Models;

public class MaintenanceProvider
{
    public int MaintenanceProviderId { get; set; }

    [Required, StringLength(150)]
    [Display(Name = "Provider name")]
    public string ProviderName { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = string.Empty;

    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }

    public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; } = new List<MaintenanceRecord>();
}
	}
}
