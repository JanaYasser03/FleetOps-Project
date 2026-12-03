using FleetOps.Services.Fleet;

namespace FleetOps.Services.Recommendation;

public class RecommendationService : IRecommendationService
{
    private readonly IVehicleService _vehicles;
    private readonly IDriverService _drivers;

    // The service depends on interfaces only, so tests can pass fake (in-memory) services.
    public RecommendationService(IVehicleService vehicles, IDriverService drivers)
    {
        _vehicles = vehicles;
        _drivers = drivers;
    }

    public async Task<RecommendationResult> GetEligibleResourcesAsync(RecommendationRequest request)
    {
        // Same rule as the DriverShift model: a time window must end after it starts.
        if (request.End <= request.Start)
        {
            throw new ArgumentException("End must be after Start.", nameof(request));
        }

        var result = new RecommendationResult();

        // Vehicle: Available status + enough capacity (rule lives in VehicleService).
        result.EligibleVehicles = await _vehicles.GetAvailableVehiclesAsync(request.RequiredCapacity);

        // Driver: Active, valid licence, and a shift covering the whole window (rule lives in DriverService).
        result.AvailableDrivers = await _drivers.GetAvailableDriversAsync(request.Start, request.End);

        // TODO (waiting for the delivery / maintenance data from the team):
        //  - exclude vehicles and drivers already assigned to an overlapping delivery
        //  - maintenance check beyond Vehicle.Status
        //  - ranking with the agreed criteria and weights

        return result;
    }
}
