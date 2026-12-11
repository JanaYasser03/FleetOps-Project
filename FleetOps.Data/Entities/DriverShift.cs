using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public class DriverShift : IValidatableObject
{
    public int ShiftId { get; set; }

    [Display(Name = "Driver")]
    [Range(1, int.MaxValue, ErrorMessage = "Please choose a driver.")]
    public int DriverId { get; set; }
    public Driver? Driver { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "Start time")]
    public DateTime StartTime { get; set; }

    [DataType(DataType.DateTime)]
    [Display(Name = "End time")]
    public DateTime EndTime { get; set; }

    public ShiftStatus Status { get; set; } = ShiftStatus.Scheduled;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
        {
            yield return new ValidationResult(
                "End time must be after the start time.",
                new[] { nameof(EndTime) });
        }
    }
}
