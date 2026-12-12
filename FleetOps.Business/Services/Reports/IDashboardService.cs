using FleetOps.Models;

namespace FleetOps.Services.Reports;

public record DashboardSummaryData(
    int TotalDeliveries,
    int PendingDeliveries,
    int ActiveDeliveries,
    int DeliveredDeliveries,
    int CompletionRatePercent,
    int OpenComplaints,
    int TotalCustomers,
    int TotalVehicles,
    int AvailableVehicles,
    int TotalDrivers,
    int ActiveDrivers,
    int MaintenanceDueNext7Days,
    int OverdueMaintenance);

public record DeliveryActivityData(
    DateTime Date,
    string DayLabel,
    int DeliveredCount,
    int InProgressCount);

public interface IDashboardService
{
    Task<DashboardSummaryData> GetSummaryAsync();
    Task<List<DeliveryActivityData>> GetActivityAsync();
    Task<List<Delivery>> GetRecentDeliveriesAsync(int take);
}
