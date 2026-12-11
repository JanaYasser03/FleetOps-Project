using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.ViewModels;

namespace FleetOps.Dtos.Response;

public class DashboardSummaryResponse
{
    public int TotalDeliveries { get; set; }
    public int PendingDeliveries { get; set; }
    public int ActiveDeliveries { get; set; }
    public int DeliveredDeliveries { get; set; }
    public int CompletionRatePercent { get; set; }
    public int OpenComplaints { get; set; }
    public int TotalCustomers { get; set; }
    public int TotalVehicles { get; set; }
    public int AvailableVehicles { get; set; }
    public int TotalDrivers { get; set; }
    public int ActiveDrivers { get; set; }
    public int MaintenanceDueNext7Days { get; set; }
    public int OverdueMaintenance { get; set; }
}
