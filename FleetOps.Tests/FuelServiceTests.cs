using FleetOps.Models;
using FleetOps.Services.Fleet;

namespace FleetOps.Tests;

public class FuelServiceTests
{
    [Fact]
    public async Task GetSummaryAsync_GroupsByVehicleAndDateRange()
    {
        await using var db = TestDbFactory.Create();
        var v1 = new Vehicle { PlateNumber = "ABC-111", Make = "Ford", Model = "Transit", Year = 2023, Capacity = 1000, FuelType = FuelType.Diesel, Status = VehicleStatus.Available };
        var v2 = new Vehicle { PlateNumber = "XYZ-222", Make = "Isuzu", Model = "NPR", Year = 2024, Capacity = 2000, FuelType = FuelType.Diesel, Status = VehicleStatus.Available };
        db.Vehicles.AddRange(v1, v2);
        await db.SaveChangesAsync();

        db.FuelRecords.AddRange(
            new FuelRecord { VehicleID = v1.VehicleId, DriverID = 1, DeliveryID = 1, FuelDate = new DateTime(2026, 5, 1), Quantity = 20, Cost = 400, MileageAtRefuel = 1000, FuelStation = "Total" },
            new FuelRecord { VehicleID = v1.VehicleId, DriverID = 1, DeliveryID = 2, FuelDate = new DateTime(2026, 5, 2), Quantity = 30, Cost = 600, MileageAtRefuel = 1200, FuelStation = "Shell" },
            new FuelRecord { VehicleID = v2.VehicleId, DriverID = 2, DeliveryID = 3, FuelDate = new DateTime(2026, 6, 1), Quantity = 50, Cost = 1000, MileageAtRefuel = 500, FuelStation = "Mobil" });
        await db.SaveChangesAsync();

        var service = new FuelService(db);
        var summary = await service.GetSummaryAsync(new DateTime(2026, 5, 1), new DateTime(2026, 5, 31));

        var item = Assert.Single(summary);
        Assert.Equal(v1.VehicleId, item.VehicleId);
        Assert.Equal("ABC-111", item.VehiclePlate);
        Assert.Equal(2, item.Refuels);
        Assert.Equal(50, item.TotalQuantity);
        Assert.Equal(1000, item.TotalCost);
    }
}
