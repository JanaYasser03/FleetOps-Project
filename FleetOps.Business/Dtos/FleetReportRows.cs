using FleetOps.Models;

namespace FleetOps.Business.Dtos;

// The rows of the fleet report. They live here because the report service builds them.

public class VehicleUtilizationRow
{
    public string PlateNumber { get; set; } = string.Empty;
    public string VehicleName { get; set; } = string.Empty;
    public VehicleStatus Status { get; set; }
    public int Deliveries { get; set; }
    public int Completed { get; set; }
    public int DaysUsed { get; set; }
    public int UtilizationPercent { get; set; }
    public decimal FuelCost { get; set; }
    public decimal MaintenanceCost { get; set; }
    public decimal TotalCost => FuelCost + MaintenanceCost;
}

public class DriverPerformanceRow
{
    public string FullName { get; set; } = string.Empty;
    public EmploymentStatus EmploymentStatus { get; set; }
    public DateOnly LicenseExpiryDate { get; set; }
    public bool LicenseExpired { get; set; }
    public int Assigned { get; set; }
    public int Completed { get; set; }
    public int Failed { get; set; }
    public int OnTime { get; set; }
    public int OpenComplaints { get; set; }
    public int OnTimePercent => Completed == 0 ? 0 : (int)Math.Round(OnTime * 100.0 / Completed);
}

public class FuelRow
{
    public string PlateNumber { get; set; } = string.Empty;
    public int Refuels { get; set; }
    public decimal Litres { get; set; }
    public decimal Cost { get; set; }
    public decimal AveragePrice => Litres == 0 ? 0m : Math.Round(Cost / Litres, 2);
}

public class MaintenanceTypeRow
{
    public MaintenanceType Type { get; set; }
    public int Jobs { get; set; }
    public decimal Cost { get; set; }
}
