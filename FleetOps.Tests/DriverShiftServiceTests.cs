using FleetOps.Models;
using FleetOps.Services.Fleet;

namespace FleetOps.Tests;

public class DriverShiftServiceTests
{
    [Fact]
    public async Task HasOverlapAsync_DetectsOverlap_AndIgnoresCancelledOrSelf()
    {
        await using var db = TestDbFactory.Create();
        var baseTime = new DateTime(2026, 6, 1, 8, 0, 0);

        var activeShift = new DriverShift { DriverId = 1, StartTime = baseTime, EndTime = baseTime.AddHours(8), Status = ShiftStatus.Scheduled };
        var cancelledShift = new DriverShift { DriverId = 2, StartTime = baseTime, EndTime = baseTime.AddHours(8), Status = ShiftStatus.Cancelled };
        db.DriverShifts.AddRange(activeShift, cancelledShift);
        await db.SaveChangesAsync();

        var service = new DriverShiftService(db);

        Assert.True(await service.HasOverlapAsync(1, baseTime.AddHours(2), baseTime.AddHours(6)));
        Assert.False(await service.HasOverlapAsync(1, baseTime.AddHours(2), baseTime.AddHours(6), excludeShiftId: activeShift.ShiftId));
        Assert.False(await service.HasOverlapAsync(1, baseTime.AddHours(8), baseTime.AddHours(12)));
        Assert.False(await service.HasOverlapAsync(2, baseTime.AddHours(2), baseTime.AddHours(6)));
    }

    [Fact]
    public async Task CreateAsync_And_DeleteAsync_WorkCorrectly()
    {
        await using var db = TestDbFactory.Create();
        var driver = new Driver { FullName = "D1", PhoneNumber = "0101", LicenseNumber = "L1", LicenseExpiryDate = DateOnly.FromDateTime(DateTime.Today.AddYears(1)), EmploymentStatus = EmploymentStatus.Active };
        db.Drivers.Add(driver);
        await db.SaveChangesAsync();

        var service = new DriverShiftService(db);
        var shift = new DriverShift
        {
            DriverId = driver.DriverId,
            StartTime = DateTime.UtcNow.AddHours(1),
            EndTime = DateTime.UtcNow.AddHours(9),
            Status = ShiftStatus.Scheduled
        };

        await service.CreateAsync(shift);
        var loaded = await service.GetByIdAsync(shift.ShiftId);
        Assert.NotNull(loaded);

        await service.DeleteAsync(shift.ShiftId);
        Assert.Null(await service.GetByIdAsync(shift.ShiftId));
    }
}
