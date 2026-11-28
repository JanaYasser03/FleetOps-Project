using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.ViewComponents;

// Real fleet numbers for the dashboard: vehicle status counts + documents/licences that need attention.
// Use it on any page with:  @await Component.InvokeAsync("FleetSummary")
public class FleetSummaryViewComponent : ViewComponent
{
    private readonly IVehicleService _vehicles;
    private readonly IVehicleDocumentService _documents;
    private readonly IDriverService _drivers;

    public FleetSummaryViewComponent(IVehicleService vehicles, IVehicleDocumentService documents, IDriverService drivers)
    {
        _vehicles = vehicles;
        _documents = documents;
        _drivers = drivers;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var vehicles = await _vehicles.GetAllAsync(null, null);

        var model = new FleetSummaryViewModel
        {
            Total = vehicles.Count,
            Available = vehicles.Count(v => v.Status == VehicleStatus.Available),
            Assigned = vehicles.Count(v => v.Status == VehicleStatus.Assigned),
            UnderMaintenance = vehicles.Count(v => v.Status == VehicleStatus.UnderMaintenance),
            OutOfService = vehicles.Count(v => v.Status == VehicleStatus.OutOfService),
            ExpiringDocuments = await _documents.GetExpiringAsync(FleetRules.ExpiryWarningDays),
            ExpiringLicenses = await _drivers.GetLicensesExpiringAsync(FleetRules.ExpiryWarningDays)
        };

        return View(model);
    }
}

public class FleetSummaryViewModel
{
    public int Total { get; set; }
    public int Available { get; set; }
    public int Assigned { get; set; }
    public int UnderMaintenance { get; set; }
    public int OutOfService { get; set; }
    public List<VehicleDocument> ExpiringDocuments { get; set; } = new();
    public List<Driver> ExpiringLicenses { get; set; } = new();

    public int Percent(int count) => Total == 0 ? 0 : (int)Math.Round(count * 100.0 / Total);
}
