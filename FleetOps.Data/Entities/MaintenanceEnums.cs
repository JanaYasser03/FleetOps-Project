using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

// Stored in the database as text (nvarchar), like the other enums in FleetEnums.cs.
// The requirements list "maintenance type" and "status" but not their values,
// so the values below are proposed and should be confirmed with the team.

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