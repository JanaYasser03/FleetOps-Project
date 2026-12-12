using FleetOps.Models;
using FleetOps.Services.Fleet;
using FleetOps.Services.Reports;

namespace FleetOps.Tests;

public class DashboardAndComplaintServiceTests
{
    [Fact]
    public async Task DashboardService_GetSummaryAsync_ComputesCountsCorrectly()
    {
        await using var db = TestDbFactory.Create();
        db.Deliveries.AddRange(
            new Delivery { CustomerId = 1, PickupAddress = "A", DeliveryAddress = "B", ScheduledDate = DateTime.UtcNow, DurationHours = 4, RequiredCapacity = 5, Status = DeliveryStatus.Delivered },
            new Delivery { CustomerId = 1, PickupAddress = "A", DeliveryAddress = "C", ScheduledDate = DateTime.UtcNow, DurationHours = 4, RequiredCapacity = 5, Status = DeliveryStatus.Pending });
        db.Vehicles.Add(new Vehicle { PlateNumber = "P-1", Make = "Ford", Model = "Van", Year = 2024, Capacity = 500, FuelType = FuelType.Diesel, Status = VehicleStatus.Available });
        db.DriverComplaints.Add(new DriverComplaint { DriverId = 1, VehicleId = 1, IssueType = VehicleIssueType.Brakes, Description = "Brake noise squeaking", Status = ComplaintStatus.Open });
        await db.SaveChangesAsync();

        var service = new DashboardService(db);
        var summary = await service.GetSummaryAsync();

        Assert.Equal(2, summary.TotalDeliveries);
        Assert.Equal(1, summary.DeliveredDeliveries);
        Assert.Equal(1, summary.PendingDeliveries);
        Assert.Equal(50, summary.CompletionRatePercent);
        Assert.Equal(1, summary.TotalVehicles);
        Assert.Equal(1, summary.AvailableVehicles);
        Assert.Equal(1, summary.OpenComplaints);
    }

    [Fact]
    public async Task ComplaintService_SetStatusAsync_UpdatesStatus()
    {
        await using var db = TestDbFactory.Create();
        var vehicle = new Vehicle { PlateNumber = "P-2", Make = "Ford", Model = "Van", Year = 2024, Capacity = 500, FuelType = FuelType.Diesel, Status = VehicleStatus.Available };
        db.Vehicles.Add(vehicle);
        await db.SaveChangesAsync();

        var complaint = new DriverComplaint { DriverId = 1, VehicleId = vehicle.VehicleId, IssueType = VehicleIssueType.Tyres, Description = "Low pressure on front tyre", Status = ComplaintStatus.Open };
        db.DriverComplaints.Add(complaint);
        await db.SaveChangesAsync();

        var service = new ComplaintService(db);
        Assert.True(await service.SetStatusAsync(complaint.ComplaintId, ComplaintStatus.Resolved));
        Assert.False(await service.SetStatusAsync(999, ComplaintStatus.Resolved));

        var saved = await service.GetByIdAsync(complaint.ComplaintId);
        Assert.Equal(ComplaintStatus.Resolved, saved!.Status);
    }
}
