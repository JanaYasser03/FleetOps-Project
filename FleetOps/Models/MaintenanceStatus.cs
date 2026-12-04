using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

public enum MaintenanceStatus
{
    Scheduled,
    [Display(Name = "In progress")] InProgress,
    Completed,
    Cancelled
}       