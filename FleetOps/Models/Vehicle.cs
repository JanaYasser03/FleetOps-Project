using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public class Vehicle
{
    public int VehicleId { get; set; }

    [Required, StringLength(30)]
    [Display(Name = "Plate number")]
    public string PlateNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vehicle make is required.")]
    [StringLength(50, MinimumLength = 2)]
    [RegularExpression(@"^(?=.*[A-Za-z])[A-Za-z0-9 .-]+$",
    ErrorMessage = "Make must contain letters and valid characters.")]
    public string Make { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vehicle model is required.")]
    [StringLength(50, MinimumLength = 1)]
    [RegularExpression(@"^[A-Za-z0-9][A-Za-z0-9 .-]*$",
        ErrorMessage = "Model contains invalid characters.")]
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

    public ICollection<VehicleDocument> Documents { get; set; } = new List<VehicleDocument>();
    public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; } = new List<MaintenanceRecord>();

    public IEnumerable<DocumentType> ExpiredRequiredDocuments =>
        FleetRules.RequiredDocumentTypes.Where(type =>
            Documents.Any(d => d.DocumentType == type) &&
            !Documents.Any(d => d.DocumentType == type && !d.IsExpired));

    public bool IsAssignable => Status == VehicleStatus.Available && !ExpiredRequiredDocuments.Any();
}
