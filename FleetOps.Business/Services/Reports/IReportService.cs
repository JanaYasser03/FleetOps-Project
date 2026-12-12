using FleetOps.Business.Dtos;

namespace FleetOps.Services.Reports;

public record FleetReportData(
    DateOnly From,
    DateOnly To,
    int? VehicleId,
    int DaysInRange,
    int TotalDeliveries,
    int TotalVehicles,
    int AvailableVehicles,
    int AssignedVehicles,
    int UnderMaintenanceVehicles,
    int OutOfServiceVehicles,
    int TotalDrivers,
    int ActiveDrivers,
    int AvailableDriversNow,
    int DocumentsExpiringSoon,
    int DocumentsExpired,
    int FleetUtilizationPercent,
    List<VehicleUtilizationRow> Utilization,
    List<DriverPerformanceRow> DriverPerformance,
    decimal FuelLitres,
    decimal FuelCost,
    List<FuelRow> Fuel,
    int MaintenanceJobs,
    decimal MaintenanceCost,
    List<MaintenanceTypeRow> MaintenanceByType,
    decimal OtherExpenseCost,
    decimal GrandTotal);

public interface IReportService
{
    Task<FleetReportData> GetFleetReportAsync(DateOnly? from, DateOnly? to, int? vehicleId);
}
