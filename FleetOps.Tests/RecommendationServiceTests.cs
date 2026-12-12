using FleetOps.Models;
using FleetOps.Services.Deliveries;
using FleetOps.Services.Fleet;
using FleetOps.Services.Pricing;
using FleetOps.Services.Recommendation;

namespace FleetOps.Tests;

public class RecommendationServiceTests
{
    private static DeliveryService CreateDeliveryService(FleetOps.Data.ApplicationDbContext db)
    {
        var pricing = new DeliveryPricing(new GovernoratePrices(new Dictionary<string, decimal>()));
        return new DeliveryService(db, new DriverService(db), new VehicleService(db), pricing);
    }

    [Fact]
    public async Task GetRecommendationsAsync_ReturnsEmpty_WhenDeliveryDoesNotExist()
    {
        await using var db = TestDbFactory.Create();
        var service = new RecommendationService(CreateDeliveryService(db), db);

        var result = await service.GetRecommendationsAsync(999);

        Assert.Empty(result.Vehicles);
        Assert.Empty(result.AvailableDrivers);
    }

    [Fact]
    public async Task GetRecommendationsAsync_RanksEligibleVehicles_AndListsAvailableDrivers()
    {
        await using var db = TestDbFactory.Create();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var start = DateTime.Today.AddDays(1).AddHours(10);

        var customer = new Customer { FullName = "Cust", PhoneNumber = "0100", Address = "Cairo" };
        var vBest = new Vehicle { PlateNumber = "FIT-600", Make = "Ford", Model = "Transit", Year = 2024, Capacity = 600, FuelType = FuelType.Diesel, Status = VehicleStatus.Available };
        var vBig = new Vehicle { PlateNumber = "BIG-2000", Make = "Isuzu", Model = "NPR", Year = 2024, Capacity = 2000, FuelType = FuelType.Diesel, Status = VehicleStatus.Available };
        var driver = new Driver { FullName = "Driver A", PhoneNumber = "0101", LicenseNumber = "L1", LicenseExpiryDate = today.AddYears(1), EmploymentStatus = EmploymentStatus.Active };
        db.Customers.Add(customer);
        db.Vehicles.AddRange(vBest, vBig);
        db.Drivers.Add(driver);
        await db.SaveChangesAsync();

        db.DriverShifts.Add(new DriverShift { DriverId = driver.DriverId, StartTime = start.AddHours(-1), EndTime = start.AddHours(6), Status = ShiftStatus.Scheduled });
        var delivery = new Delivery { CustomerId = customer.CustomerId, PickupAddress = "A", DeliveryAddress = "B", ScheduledDate = start, DurationHours = 4, RequiredCapacity = 500, Status = DeliveryStatus.Pending };
        db.Deliveries.Add(delivery);
        await db.SaveChangesAsync();

        var service = new RecommendationService(CreateDeliveryService(db), db);
        var result = await service.GetRecommendationsAsync(delivery.DeliveryId);

        Assert.Equal(2, result.Vehicles.Count);
        Assert.Equal("FIT-600", result.Vehicles[0].Vehicle.PlateNumber);
        Assert.Single(result.AvailableDrivers);
    }
}
