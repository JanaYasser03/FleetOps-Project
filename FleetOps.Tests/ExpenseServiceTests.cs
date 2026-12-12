using FleetOps.Models;
using FleetOps.Services.Fleet;

namespace FleetOps.Tests;

public class ExpenseServiceTests
{
    [Fact]
    public async Task GetFilteredAsync_FiltersAndPaginates()
    {
        await using var db = TestDbFactory.Create();
        db.Expenses.AddRange(
            new Expense { VehicleID = 1, DriverID = 1, DeliveryID = 1, ApplicationUserID = "u1", ExpenseType = "Toll", Amount = 50, ExpenseDate = new DateTime(2026, 1, 1) },
            new Expense { VehicleID = 1, DriverID = 2, DeliveryID = 2, ApplicationUserID = "u1", ExpenseType = "Parking", Amount = 30, ExpenseDate = new DateTime(2026, 1, 2) },
            new Expense { VehicleID = 2, DriverID = 1, DeliveryID = 3, ApplicationUserID = "u1", ExpenseType = "Toll", Amount = 70, ExpenseDate = new DateTime(2026, 1, 3) });
        await db.SaveChangesAsync();

        var service = new ExpenseService(db);
        var result = await service.GetFilteredAsync(vehicleId: 1, driverId: null, deliveryId: null, page: 1, pageSize: 10);

        Assert.Equal(2, result.Count);
        Assert.Equal("Parking", result[0].ExpenseType); // newest first
    }

    [Fact]
    public async Task UpdateAsync_And_DeleteIfExistsAsync_HandleMissingAndExisting()
    {
        await using var db = TestDbFactory.Create();
        var vehicle = new Vehicle { PlateNumber = "V-1", Make = "Ford", Model = "Transit", Year = 2023, Capacity = 1000, FuelType = FuelType.Diesel, Status = VehicleStatus.Available };
        var driver = new Driver { FullName = "Driver 1", PhoneNumber = "01000000001", LicenseNumber = "LIC-1", LicenseExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddYears(1)), EmploymentStatus = EmploymentStatus.Active };
        db.Vehicles.Add(vehicle);
        db.Drivers.Add(driver);
        await db.SaveChangesAsync();

        var expense = new Expense
        {
            VehicleID = vehicle.VehicleId,
            DriverID = driver.DriverId,
            DeliveryID = 1,
            ApplicationUserID = "u1",
            ExpenseType = "Toll",
            Amount = 40,
            ExpenseDate = DateTime.UtcNow
        };
        db.Expenses.Add(expense);
        await db.SaveChangesAsync();

        var service = new ExpenseService(db);

        Assert.False(await service.UpdateAsync(999, "Other", 10, DateTime.UtcNow, null));
        Assert.True(await service.UpdateAsync(expense.ExpenseID, " Bridge ", 95, DateTime.UtcNow, " note "));

        var updated = await service.GetByIdAsync(expense.ExpenseID);
        Assert.NotNull(updated);
        Assert.Equal("Bridge", updated!.ExpenseType);
        Assert.Equal(95, updated.Amount);
        Assert.Equal("note", updated.Description);

        Assert.False(await service.DeleteIfExistsAsync(999));
        Assert.True(await service.DeleteIfExistsAsync(expense.ExpenseID));
        Assert.Null(await service.GetByIdAsync(expense.ExpenseID));
    }
}
