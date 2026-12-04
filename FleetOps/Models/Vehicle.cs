using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public class Vehicle
{
    public int VehicleId { get; set; }

    [Required, StringLength(30)]
    [Display(Name = "Plate number")]
    public string PlateNumber { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string Make { get; set; } = string.Empty;

    [Required, StringLength(80)]
    public string Model { get; set; } = string.Empty;

    [Range(1980, 2100, ErrorMessage = "Enter a valid year (1980 or later).")]
    public short Year { get; set; }

    [Range(0.01, 99999999.99, ErrorMessage = "Capacity must be greater than 0.")]
    [Display(Name = "Capacity (kg)")]
    public decimal Capacity { get; set; }

    [Display(Name = "Fuel type")]
    public FuelType FuelType { get; set; }

    [Range(0, 9999999999.99, ErrorMessage = "Mileage cannot be negative.")]
    [Display(Name = "Current mileage (km)")]
    public decimal CurrentMileage { get; set; }

    public VehicleStatus Status { get; set; } = VehicleStatus.Available;

    public DateTime CreatedAt { get; set; }

    // Documents that belong to this vehicle (registration, insurance, ...).
    public ICollection<VehicleDocument> Documents { get; set; } = new List<VehicleDocument>();

    // Read-only helpers (not stored in the database). Documents must be loaded (.Include) for these to be correct.

    /// <summary>Registration / Insurance types that are on file but have no valid (non-expired) document.</summary>
    public IEnumerable<DocumentType> ExpiredRequiredDocuments =>
        FleetRules.RequiredDocumentTypes.Where(type =>
            Documents.Any(d => d.DocumentType == type) &&
            !Documents.Any(d => d.DocumentType == type && !d.IsExpired));

    /// <summary>True when the vehicle can be given to a delivery: Available and no expired registration/insurance.</summary>
    public bool IsAssignable => Status == VehicleStatus.Available && !ExpiredRequiredDocuments.Any();
}
