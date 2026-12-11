using FleetOps.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FleetOps.ViewModels;

// Fleet Manager reporting screen: one page that answers the six report questions
// in the requirements (utilization, driver performance, fuel, maintenance cost,
// fleet expense, availability) for a chosen date range.
public class FleetReportViewModel
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public int? VehicleId { get; set; }

    public List<SelectListItem> VehicleOptions { get; set; } = new();
    public int DaysInRange { get; set; }

    // Availability
    public int TotalVehicles { get; set; }
    public int AvailableVehicles { get; set; }
    public int AssignedVehicles { get; set; }
    public int UnderMaintenanceVehicles { get; set; }
    public int OutOfServiceVehicles { get; set; }

    public int TotalDrivers { get; set; }
    public int ActiveDrivers { get; set; }
    public int AvailableDriversNow { get; set; }
    public int DocumentsExpiringSoon { get; set; }
    public int DocumentsExpired { get; set; }

    // Utilization
    public List<VehicleUtilizationRow> Utilization { get; set; } = new();
    public int FleetUtilizationPercent { get; set; }

    // Driver performance
    public List<DriverPerformanceRow> DriverPerformance { get; set; } = new();

    // Fuel consumption
    public List<FuelRow> Fuel { get; set; } = new();
    public decimal FuelLitres { get; set; }
    public decimal FuelCost { get; set; }
    public decimal FuelAveragePrice => FuelLitres == 0 ? 0m : Math.Round(FuelCost / FuelLitres, 2);

    // Maintenance cost
    public List<MaintenanceTypeRow> MaintenanceByType { get; set; } = new();
    public int MaintenanceJobs { get; set; }
    public decimal MaintenanceCost { get; set; }

    // Fleet expense
    public decimal OtherExpenseCost { get; set; }
    public decimal GrandTotal => FuelCost + MaintenanceCost + OtherExpenseCost;
}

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
