using FleetOps.Business.Dtos;

namespace FleetOps.Dtos.Response;

public class FleetReportApiResponse
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }
    public int? VehicleId { get; set; }
    public int DaysInRange { get; set; }

    /// <summary>Deliveries scheduled inside the range (after the optional vehicle filter).</summary>
    public int TotalDeliveries { get; set; }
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
    public int FleetUtilizationPercent { get; set; }
    public List<VehicleUtilizationRow> Utilization { get; set; } = new();
    public List<DriverPerformanceRow> DriverPerformance { get; set; } = new();
    public decimal FuelLitres { get; set; }
    public decimal FuelCost { get; set; }
    public List<FuelRow> Fuel { get; set; } = new();
    public int MaintenanceJobs { get; set; }
    public decimal MaintenanceCost { get; set; }
    public List<MaintenanceTypeRow> MaintenanceByType { get; set; } = new();
    public decimal OtherExpenseCost { get; set; }
    public decimal GrandTotal { get; set; }
}
