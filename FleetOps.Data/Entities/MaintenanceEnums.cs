using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;


public enum MaintenanceType
{
    [Display(Name = "Routine service")] RoutineService,
    [Display(Name = "Oil change")] OilChange,
    Tires,
    Brakes,
    Battery,
    Inspection,
    Repair,
    Other
}

public enum MaintenanceStatus
{
    Scheduled,
    [Display(Name = "In progress")] InProgress,
    Completed,
    Cancelled
}