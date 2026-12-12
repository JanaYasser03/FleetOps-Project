using FleetOps.Models;
using FleetOps.Services.Fleet;

namespace FleetOps.Tests;

public class DriverServiceTests
{
    [Fact]
    public async Task GetAllAsync_FiltersBySearchAndStatus()
    {
        await using var db = TestDbFactory.Create();
        db.Drivers.AddRange(
            new Driver { FullName = "Ahmed Hassan", PhoneNumber = "0101", LicenseNumber = "LIC-100", LicenseExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddYears(1)), EmploymentStatus = EmploymentStatus.Active },
            new Driver { FullName = "Omar Adel", PhoneNumber = "0102", LicenseNumber = "LIC-200", LicenseExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddYears(1)), EmploymentStatus = EmploymentStatus.OnLeave });
        await db.SaveChangesAsync();

        var service = new DriverService(db);

        var active = await service.GetAllAsync(null, EmploymentStatus.Active);
        Assert.Single(active);
        Assert.Equal("Ahmed Hassan", active[0].FullName);

        var search = await service.GetAllAsync("LIC-200", null);
        Assert.Single(search);
        Assert.Equal("Omar Adel", search[0].FullName);
    }

    [Fact]
    public async Task LicenseNumberExistsAsync_RespectsExcludeDriverId()
    {
        await using var db = TestDbFactory.Create();
        var d1 = new Driver { FullName = "D1", PhoneNumber = "0101", LicenseNumber = "LIC-999", LicenseExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddYears(1)), EmploymentStatus = EmploymentStatus.Active };
        db.Drivers.Add(d1);
        await db.SaveChangesAsync();

        var service = new DriverService(db);

        Assert.True(await service.LicenseNumberExistsAsync(" LIC-999 "));
        Assert.False(await service.LicenseNumberExistsAsync("LIC-999", excludeDriverId: d1.DriverId));
    }

    [Fact]
    public async Task GetAvailableDriversAsync_RequiresActiveValidLicenseAndCoveringShift()
    {
        await using var db = TestDbFactory.Create();
        var start = DateTime.Today.AddDays(1).AddHours(9);
        var end = start.AddHours(4);

        var eligible = new Driver { FullName = "Eligible", PhoneNumber = "0101", LicenseNumber = "L1", LicenseExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddYears(1)), EmploymentStatus = EmploymentStatus.Active };
        var expired = new Driver { FullName = "Expired", PhoneNumber = "0102", LicenseNumber = "L2", LicenseExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddDays(-1)), EmploymentStatus = EmploymentStatus.Active };
        var noShift = new Driver { FullName = "NoShift", PhoneNumber = "0103", LicenseNumber = "L3", LicenseExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddYears(1)), EmploymentStatus = EmploymentStatus.Active };
        db.Drivers.AddRange(eligible, expired, noShift);
        await db.SaveChangesAsync();

        db.DriverShifts.AddRange(
            new DriverShift { DriverId = eligible.DriverId, StartTime = start.AddHours(-1), EndTime = end.AddHours(1), Status = ShiftStatus.Scheduled },
            new DriverShift { DriverId = expired.DriverId, StartTime = start.AddHours(-1), EndTime = end.AddHours(1), Status = ShiftStatus.Scheduled });
        await db.SaveChangesAsync();

        var service = new DriverService(db);
        var result = await service.GetAvailableDriversAsync(start, end);

        var only = Assert.Single(result);
        Assert.Equal(eligible.DriverId, only.DriverId);
    }
}
