using FleetOps.Models;
using FleetOps.Services.Deliveries;
using FleetOps.Services.Fleet;
using FleetOps.Services.Portal;
using FleetOps.Services.Pricing;

namespace FleetOps.Tests;

public class CustomerCancelTests
{
    private static CustomerPortalService CreatePortalService(FleetOps.Data.ApplicationDbContext db)
    {
        var pricing = new DeliveryPricing(new GovernoratePrices(new Dictionary<string, decimal>()));
        var deliveries = new DeliveryService(db, new DriverService(db), new VehicleService(db), pricing);
        return new CustomerPortalService(db, deliveries, pricing);
    }

    private static async Task<(Customer Customer, Delivery Delivery)> SeedAsync(
        FleetOps.Data.ApplicationDbContext db, DeliveryStatus status, decimal? paidAmount)
    {
        var customer = new Customer { FullName = "Cust", PhoneNumber = "0100", Address = "Cairo" };
        db.Customers.Add(customer);
        await db.SaveChangesAsync();

        var delivery = new Delivery
        {
            CustomerId = customer.CustomerId,
            PickupAddress = "A",
            DeliveryAddress = "B",
            ScheduledDate = DateTime.Today.AddDays(1).AddHours(10),
            DurationHours = 2,
            RequiredCapacity = 10,
            Governorate = "Cairo",
            TotalPrice = 80,
            Status = status
        };
        db.Deliveries.Add(delivery);
        await db.SaveChangesAsync();

        if (paidAmount is { } amount)
        {
            db.Payments.Add(new Payment
            {
                DeliveryId = delivery.DeliveryId,
                Amount = amount,
                Method = PaymentMethod.Cash,
                Status = PaymentStatus.Paid,
                PaymentDate = DateTime.UtcNow,
                RecordedByUserId = "customer-1"
            });
            await db.SaveChangesAsync();
        }

        return (customer, delivery);
    }

    [Fact]
    public async Task CancelPendingDeliveryAsync_CancelsPaidPendingDelivery_AndReportsRefund()
    {
        await using var db = TestDbFactory.Create();
        var (customer, delivery) = await SeedAsync(db, DeliveryStatus.Pending, 80m);
        var portal = CreatePortalService(db);

        var (found, conflict, refund) = await portal.CancelPendingDeliveryAsync(
            customer.CustomerId, delivery.DeliveryId, "customer-1");

        Assert.True(found);
        Assert.Null(conflict);
        Assert.Equal(80m, refund);

        var saved = db.Deliveries.Single(d => d.DeliveryId == delivery.DeliveryId);
        Assert.Equal(DeliveryStatus.Cancelled, saved.Status);

        var note = db.DeliveryStatusHistories
            .Where(h => h.DeliveryId == delivery.DeliveryId && h.NewStatus == DeliveryStatus.Cancelled)
            .Select(h => h.Notes)
            .Single();
        Assert.Contains("Cancelled by customer", note);
        Assert.Contains("Refund needed: 80", note);

        // A cancelled delivery is not "paid" any more, whatever payment rows it still carries.
        var deliveries = new DeliveryService(db, new DriverService(db), new VehicleService(db),
            new DeliveryPricing(new GovernoratePrices(new Dictionary<string, decimal>())));
        Assert.False(await deliveries.IsPaidAsync(delivery.DeliveryId));

        var payments = new PaymentService(db);
        Assert.False(await payments.HasLivePaymentAsync(delivery.DeliveryId));
    }

    [Fact]
    public async Task CancelPendingDeliveryAsync_CancelsUnpaidPendingDelivery_WithoutRefund()
    {
        await using var db = TestDbFactory.Create();
        var (customer, delivery) = await SeedAsync(db, DeliveryStatus.Pending, null);
        var portal = CreatePortalService(db);

        var (found, conflict, refund) = await portal.CancelPendingDeliveryAsync(
            customer.CustomerId, delivery.DeliveryId, "customer-1");

        Assert.True(found);
        Assert.Null(conflict);
        Assert.Equal(0m, refund);
        Assert.Equal(DeliveryStatus.Cancelled, db.Deliveries.Single(d => d.DeliveryId == delivery.DeliveryId).Status);
    }

    [Fact]
    public async Task CancelPendingDeliveryAsync_RefusesOnceTheDeliveryIsAssigned()
    {
        await using var db = TestDbFactory.Create();
        var (customer, delivery) = await SeedAsync(db, DeliveryStatus.Assigned, 80m);
        var portal = CreatePortalService(db);

        var (found, conflict, refund) = await portal.CancelPendingDeliveryAsync(
            customer.CustomerId, delivery.DeliveryId, "customer-1");

        Assert.True(found);
        Assert.NotNull(conflict);
        Assert.Contains("Assigned", conflict);
        Assert.Equal(0m, refund);
        Assert.Equal(DeliveryStatus.Assigned, db.Deliveries.Single(d => d.DeliveryId == delivery.DeliveryId).Status);
    }

    [Fact]
    public async Task CancelPendingDeliveryAsync_RefusesAnotherCustomersDelivery()
    {
        await using var db = TestDbFactory.Create();
        var (_, delivery) = await SeedAsync(db, DeliveryStatus.Pending, 80m);
        var other = new Customer { FullName = "Other", PhoneNumber = "0101", Address = "Giza" };
        db.Customers.Add(other);
        await db.SaveChangesAsync();

        var portal = CreatePortalService(db);
        var (found, _, _) = await portal.CancelPendingDeliveryAsync(other.CustomerId, delivery.DeliveryId, "other-1");

        Assert.False(found);
        Assert.Equal(DeliveryStatus.Pending, db.Deliveries.Single(d => d.DeliveryId == delivery.DeliveryId).Status);
    }
}
