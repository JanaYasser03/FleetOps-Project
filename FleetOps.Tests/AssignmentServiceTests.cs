using FleetOps.Models;
using FleetOps.Services.Deliveries;
using FleetOps.Services.Fleet;
using FleetOps.Services.Pricing;

namespace FleetOps.Tests;

public class AssignmentServiceTests
{
    private static DeliveryService CreateDeliveryService(FleetOps.Data.ApplicationDbContext db)
    {
        var pricing = new DeliveryPricing(new GovernoratePrices(new Dictionary<string, decimal>()));
        return new DeliveryService(db, new DriverService(db), new VehicleService(db), pricing);
    }

    [Fact]
    public async Task CreateAsync_AssignsPaidDelivery_AndAddsReason()
    {
        await using var db = TestDbFactory.Create();
        var today = DateOnly.FromDateTime(DateTime.Today);
        var start = DateTime.Today.AddDays(1).AddHours(10);

        var customer = new Customer { FullName = "Cust", PhoneNumber = "0100", Address = "Cairo" };
        var vehicle = new Vehicle { PlateNumber = "V-10", Make = "Ford", Model = "Transit", Year = 2024, Capacity = 1000, FuelType = FuelType.Diesel, Status = VehicleStatus.Available };
        var driver = new Driver { FullName = "Drv", PhoneNumber = "0101", LicenseNumber = "L10", LicenseExpiryDate = today.AddYears(1), EmploymentStatus = EmploymentStatus.Active };
        db.Customers.Add(customer);
        db.Vehicles.Add(vehicle);
        db.Drivers.Add(driver);
        await db.SaveChangesAsync();

        db.DriverShifts.Add(new DriverShift { DriverId = driver.DriverId, StartTime = start.AddHours(-1), EndTime = start.AddHours(6), Status = ShiftStatus.Scheduled });
        var delivery = new Delivery { CustomerId = customer.CustomerId, PickupAddress = "A", DeliveryAddress = "B", ScheduledDate = start, DurationHours = 4, RequiredCapacity = 500, Status = DeliveryStatus.Pending };
        db.Deliveries.Add(delivery);
        await db.SaveChangesAsync();

        db.Payments.Add(new Payment { DeliveryId = delivery.DeliveryId, Amount = 100, Method = PaymentMethod.Cash, Status = PaymentStatus.Paid, PaymentDate = DateTime.UtcNow });
        await db.SaveChangesAsync();

        var service = new AssignmentService(db, CreateDeliveryService(db));
        var (error, created) = await service.CreateAsync(delivery.DeliveryId, vehicle.VehicleId, driver.DriverId, "Closest vehicle", "admin-1");

        Assert.Null(error);
        Assert.NotNull(created);
        Assert.Equal("Closest vehicle", created!.Reason);
    }

    [Fact]
    public async Task CancelAsync_RequiresReason_AndReturnsNotFoundWhenMissing()
    {
        await using var db = TestDbFactory.Create();
        var delivery = new Delivery { CustomerId = 1, PickupAddress = "A", DeliveryAddress = "B", ScheduledDate = DateTime.UtcNow.AddDays(1), DurationHours = 4, RequiredCapacity = 100, Status = DeliveryStatus.Assigned };
        db.Deliveries.Add(delivery);
        await db.SaveChangesAsync();

        var assignment = new DeliveryAssignment { DeliveryId = delivery.DeliveryId, VehicleId = 1, DriverId = 1, AssignedByUserId = "u1", Status = AssignmentStatus.Assigned };
        db.DeliveryAssignments.Add(assignment);
        await db.SaveChangesAsync();

        var service = new AssignmentService(db, CreateDeliveryService(db));

        var missing = await service.CancelAsync(999, "reason", "u1");
        Assert.False(missing.Found);

        var noReason = await service.CancelAsync(assignment.AssignmentId, "   ", "u1");
        Assert.True(noReason.Found);
        Assert.NotNull(noReason.BadRequestError);

        var ok = await service.CancelAsync(assignment.AssignmentId, "Customer rescheduled", "u1");
        Assert.True(ok.Found);
        Assert.Null(ok.ConflictError);
        Assert.Null(ok.BadRequestError);
    }
}
