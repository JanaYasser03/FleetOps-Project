namespace FleetOps.Dtos.Response;

/// <summary>A vehicle that can take one specific delivery right now.</summary>
public class AssignmentVehicleOptionDto
{
    public int VehicleId { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

/// <summary>A driver who can take one specific delivery right now.</summary>
public class AssignmentDriverOptionDto
{
    public int DriverId { get; set; }
    public string FullName { get; set; } = string.Empty;
}

/// <summary>The vehicles and drivers the assignment dialog may offer for one delivery.</summary>
public class AssignmentOptionsDto
{
    public List<AssignmentVehicleOptionDto> Vehicles { get; set; } = new();
    public List<AssignmentDriverOptionDto> Drivers { get; set; } = new();
}
