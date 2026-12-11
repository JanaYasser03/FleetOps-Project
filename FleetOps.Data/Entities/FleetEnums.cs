using System.ComponentModel.DataAnnotations;

namespace FleetOps.Models;

// All enums below are stored in the database as text (nvarchar), as shown in the ERD.
// The [Display] names are what the user sees in dropdowns and tables.

public enum VehicleStatus
{
    Available,
    Assigned,
    [Display(Name = "Under maintenance")] UnderMaintenance,
    [Display(Name = "Out of service")] OutOfService
}

public enum FuelType
{
    Diesel,
    Petrol,
    Electric,
    Hybrid,
    [Display(Name = "Natural gas")] NaturalGas
}

public enum DocumentType
{
    Registration,
    Insurance,
    [Display(Name = "Technical inspection")] TechnicalInspection,
    [Display(Name = "Operating permit")] OperatingPermit,
    Other
}

public enum EmploymentStatus
{
    Active,
    [Display(Name = "On leave")] OnLeave,
    Suspended,
    Terminated
}

public enum ShiftStatus
{
    Scheduled,
    [Display(Name = "In progress")] InProgress,
    Completed,
    Cancelled
}

// ---------- Delivery feature ----------
// The ERD names the Status / Priority / RouteStatus / StopType columns but does not
// list their values. The values below are proposed and must be confirmed with the team.

public enum DeliveryStatus
{
    Pending,
    Assigned,
    [Display(Name = "In transit")] InTransit,
    Delivered,
    Cancelled,
    Failed
}

public enum DeliveryPriority
{
    Low,
    Normal,
    High,
    Urgent
}

public enum AssignmentStatus
{
    Assigned,
    [Display(Name = "In progress")] InProgress,
    Completed,
    Cancelled
}

public enum RouteStatus
{
    Planned,
    [Display(Name = "In progress")] InProgress,
    Completed,
    Cancelled
}

public enum StopType
{
    Pickup,
    Dropoff
}
