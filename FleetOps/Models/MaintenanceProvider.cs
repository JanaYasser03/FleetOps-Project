using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

// A garage, workshop or service company that performs maintenance on fleet vehicles.
public class MaintenanceProvider
{
	public int ProviderId { get; set; }

	[Required(ErrorMessage = "Please enter the provider name.")]
	[StringLength(150)]
	[Display(Name = "Provider name")]
	public string Name { get; set; } = string.Empty;

	[StringLength(100)]
	[Display(Name = "Contact person")]
	public string? ContactPerson { get; set; }

	[Required(ErrorMessage = "Please enter a phone number.")]
	[Phone]
	[StringLength(30)]
	[Display(Name = "Phone number")]
	public string PhoneNumber { get; set; } = string.Empty;

	[EmailAddress]
	[StringLength(256)]
	public string? Email { get; set; }

	[StringLength(300)]
	public string? Address { get; set; }

	// Inactive providers stay in the history but are hidden from the "new record" dropdown.
	[Display(Name = "Active")]
	public bool IsActive { get; set; } = true;

	[Display(Name = "Created at")]
	public DateTime CreatedAt { get; set; }

	public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; } = new List<MaintenanceRecord>();
}