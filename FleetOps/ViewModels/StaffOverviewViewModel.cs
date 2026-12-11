using FleetOps.Models;
using FleetOps.Services.Recommendation;

namespace FleetOps.ViewModels;

public class StaffOverviewViewModel
{
    public bool IsAdmin { get; set; }
    public bool IsFleetManager { get; set; }
    public bool IsDispatcher { get; set; }
    public string RoleLabel { get; set; } = "Overview";

    // Account metrics (Admin)
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }

    // Fleet metrics (Admin / FleetManager)
    public int TotalVehicles { get; set; }
    public int AvailableVehicles { get; set; }
    public int TotalDrivers { get; set; }
    public int ActiveDrivers { get; set; }

    // Delivery metrics (all staff)
    public int TotalDeliveries { get; set; }
    public int PendingDeliveries { get; set; }
    public int ActiveDeliveries { get; set; }
    public int DeliveredDeliveries { get; set; }
    public int CompletionRatePercent { get; set; }

    // Maintenance metrics (Admin / FleetManager only)
    public int MaintenanceDueNext7Days { get; set; }
    public int OverdueMaintenanceCount { get; set; }

    // Cost metrics (Admin / FleetManager only)
    public decimal MonthlyCostTotal { get; set; }

    // Dispatch / complaint metrics
    public int OpenComplaintsCount { get; set; }
    public int UnassignedPendingCount { get; set; }

    // Dispatcher: the delivery pipeline in detail
    public int AssignedDeliveries { get; set; }
    public int InTransitDeliveries { get; set; }
    public int FailedDeliveries { get; set; }
    public int DelayedDeliveries { get; set; }
    public int TodayDeliveries { get; set; }
    public int AvailableDriversCount { get; set; }

    // Fleet Manager: fleet state, documents, money and utilization
    public int VehiclesInUse { get; set; }
    public int VehiclesUnderMaintenance { get; set; }
    public int VehiclesOutOfService { get; set; }
    public int DocumentsExpiringSoon { get; set; }
    public int DocumentsExpired { get; set; }
    public decimal FuelCostTotal { get; set; }
    public decimal MaintenanceCostTotal { get; set; }
    public int UtilizationPercent { get; set; }
    public decimal TotalRunningCost => FuelCostTotal + MaintenanceCostTotal;

    // 7-day chart
    public int WeeklyOrdersTotal { get; set; }
    public int ChartMaxCount { get; set; }
    public List<DailyDeliveryBar> DailyBars { get; set; } = new();

    // Recent deliveries (live)
    public List<RecentDeliveryRow> RecentDeliveries { get; set; } = new();

    // Smart recommendation for next pending delivery
    public Delivery? NextPendingDelivery { get; set; }
    public List<VehicleRecommendation> TopRecommendations { get; set; } = new();
}

public class DailyDeliveryBar
{
    public string DayLabel { get; set; } = string.Empty;
    public bool IsToday { get; set; }
    public int DeliveredCount { get; set; }
    public int InProgressCount { get; set; }
    public int DeliveredPercent { get; set; }
    public int InProgressPercent { get; set; }
}

public class RecentDeliveryRow
{
    public int DeliveryId { get; set; }
    public DateTime ScheduledDate { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public string? DriverName { get; set; }
    public string? VehiclePlate { get; set; }
    public DeliveryStatus Status { get; set; }
}
