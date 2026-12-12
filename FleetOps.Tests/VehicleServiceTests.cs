using FleetOps.Models;
using FleetOps.Services.Fleet;

namespace FleetOps.Tests;

public class VehicleServiceTests
{
    [Fact]
    public async Task PlateNumberExistsAsync_RespectsExcludeVehicleId()
    {
        await using var db = TestDbFactory.Create();
        var v1 = new Vehicle { PlateNumber = "PLT-100", Make = "Ford", Model = "Transit", Year = 2023, Capacity = 1000, FuelType = FuelType.Diesel, Status = VehicleStatus.Available };
        db.Vehicles.Add(v1);
        await db.SaveChangesAsync();

        var service = new VehicleService(db);

        Assert.True(await service.PlateNumberExistsAsync(" PLT-100 "));
        Assert.False(await service.PlateNumberExistsAsync("PLT-100", excludeVehicleId: v1.VehicleId));
    }

    [Fact]
    public async Task GetAvailableVehiclesAsync_FiltersCapacityStatusAndExpiredDocs()
    {
        await using var db = TestDbFactory.Create();
        var today = DateOnly.FromDateTime(DateTime.Today);

        var small = new Vehicle { PlateNumber = "SMALL", Make = "Ford", Model = "Courier", Year = 2023, Capacity = 300, FuelType = FuelType.Petrol, Status = VehicleStatus.Available };
        var good = new Vehicle { PlateNumber = "GOOD", Make = "Ford", Model = "Transit", Year = 2024, Capacity = 1000, FuelType = FuelType.Diesel, Status = VehicleStatus.Available };
        var expiredDocVehicle = new Vehicle { PlateNumber = "EXPIRED", Make = "Isuzu", Model = "NPR", Year = 2024, Capacity = 2000, FuelType = FuelType.Diesel, Status = VehicleStatus.Available };
        var inMaint = new Vehicle { PlateNumber = "MAINT", Make = "Isuzu", Model = "NPR", Year = 2024, Capacity = 2000, FuelType = FuelType.Diesel, Status = VehicleStatus.UnderMaintenance };
        db.Vehicles.AddRange(small, good, expiredDocVehicle, inMaint);
        await db.SaveChangesAsync();

        db.VehicleDocuments.AddRange(
            new VehicleDocument { VehicleId = good.VehicleId, DocumentType = DocumentType.Registration, DocumentNumber = "R1", IssueDate = today.AddYears(-1), ExpiryDate = today.AddMonths(6) },
            new VehicleDocument { VehicleId = good.VehicleId, DocumentType = DocumentType.Insurance, DocumentNumber = "I1", IssueDate = today.AddYears(-1), ExpiryDate = today.AddMonths(6) },
            new VehicleDocument { VehicleId = expiredDocVehicle.VehicleId, DocumentType = DocumentType.Insurance, DocumentNumber = "I2", IssueDate = today.AddYears(-1), ExpiryDate = today.AddDays(-1) });
        await db.SaveChangesAsync();

        var service = new VehicleService(db);
        var available = await service.GetAvailableVehiclesAsync(requiredCapacity: 500, asOf: today);

        var only = Assert.Single(available);
        Assert.Equal("GOOD", only.PlateNumber);
    }
}
