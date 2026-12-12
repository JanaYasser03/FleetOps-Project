using FleetOps.Models;
using FleetOps.Services.Deliveries;

namespace FleetOps.Tests;

public class PaymentServiceTests
{
    [Fact]
    public async Task CreateAsync_AddsPaymentAndTimelineNote()
    {
        await using var db = TestDbFactory.Create();
        var customer = new Customer { FullName = "Ali", PhoneNumber = "01000000000", Address = "Cairo" };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var delivery = new Delivery
        {
            CustomerId = customer.CustomerId,
            PickupAddress = "A",
            DeliveryAddress = "B",
            ScheduledDate = DateTime.UtcNow.AddDays(1),
            DurationHours = 4,
            RequiredCapacity = 10,
            Status = DeliveryStatus.Pending
        };
        db.Deliveries.Add(delivery);
        await db.SaveChangesAsync();

        var service = new PaymentService(db);
        var created = await service.CreateAsync(new Payment
        {
            DeliveryId = delivery.DeliveryId,
            Amount = 250,
            Method = PaymentMethod.Cash,
            Status = PaymentStatus.Paid,
            PaymentDate = DateTime.UtcNow,
            RecordedByUserId = "admin-1"
        });

        Assert.True(created.PaymentId > 0);
        Assert.True(await service.HasLivePaymentAsync(delivery.DeliveryId));
        Assert.Single(db.DeliveryStatusHistories, h => h.DeliveryId == delivery.DeliveryId);
    }

    [Fact]
    public async Task DeleteAsync_ReturnsConflict_WhenDeliveryIsNotPending()
    {
        await using var db = TestDbFactory.Create();
        var delivery = new Delivery
        {
            CustomerId = 1,
            PickupAddress = "A",
            DeliveryAddress = "B",
            ScheduledDate = DateTime.UtcNow.AddDays(1),
            DurationHours = 4,
            RequiredCapacity = 10,
            Status = DeliveryStatus.Assigned
        };
        db.Deliveries.Add(delivery);
        await db.SaveChangesAsync();

        var payment = new Payment
        {
            DeliveryId = delivery.DeliveryId,
            Amount = 100,
            Method = PaymentMethod.Cash,
            Status = PaymentStatus.Paid,
            PaymentDate = DateTime.UtcNow,
            RecordedByUserId = "admin-1"
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        var service = new PaymentService(db);
        var (found, conflict) = await service.DeleteAsync(payment.PaymentId, "admin-1");

        Assert.True(found);
        Assert.NotNull(conflict);
        Assert.NotNull(await db.Payments.FindAsync(payment.PaymentId));
    }
}
