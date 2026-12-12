namespace FleetOps.Dtos.Response;

/// <summary>One ranked vehicle for the next delivery, with the reason behind its score.</summary>
public class DashboardRecommendationVehicle
{
    public int VehicleId { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public string VehicleName { get; set; } = string.Empty;
    public decimal Capacity { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal Score { get; set; }
    public string Reason { get; set; } = string.Empty;
}

/// <summary>The dashboard card: the next delivery that can be assigned, and its suggested vehicles.</summary>
public class DashboardRecommendationsResponse
{
    public int? DeliveryId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string PickupAddress { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public int AvailableDrivers { get; set; }
    public List<DashboardRecommendationVehicle> Vehicles { get; set; } = new();
}
