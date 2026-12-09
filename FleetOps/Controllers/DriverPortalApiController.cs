using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Portal;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

/// <summary>API twin of the driver dashboard. A driver only sees and changes their own deliveries.</summary>
[ApiController]
[Route("api/driver")]
[Authorize(Roles = FleetRoles.Driver)]
public class DriverPortalApiController : ControllerBase
{
    private readonly IDriverPortalService _portal;
    private readonly UserManager<ApplicationUser> _users;

    public DriverPortalApiController(IDriverPortalService portal, UserManager<ApplicationUser> users)
    {
        _portal = portal;
        _users = users;
    }

    private async Task<Driver?> GetDriverAsync()
    {
        var userId = _users.GetUserId(User);
        return userId == null ? null : await _portal.GetDriverAsync(userId);
    }

    private ObjectResult NotLinked() =>
        Problem(statusCode: StatusCodes.Status404NotFound, title: "This account is not linked to a driver profile.");

    /// <summary>Dashboard data: stats, current delivery, today's list, vehicle, shifts, licence and history.</summary>
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(DriverDashboardResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> Dashboard()
    {
        var driver = await GetDriverAsync();
        if (driver == null) return NotLinked();

        var vm = await _portal.GetDashboardAsync(driver);
        return Ok(new DriverDashboardResponse
        {
            DriverName = driver.FullName,
            Today = vm.Today,
            EmploymentStatus = driver.EmploymentStatus.ToString(),
            TodayCount = vm.TodayCount,
            CompletedToday = vm.CompletedToday,
            Remaining = vm.Remaining,
            TodayShift = vm.TodayShift == null ? null : ShiftResponse.From(vm.TodayShift),
            Current = vm.Current?.Delivery == null ? null : DriverDeliveryResponse.From(vm.Current.Delivery),
            TodayDeliveries = vm.TodayList.Select(a => DriverDeliveryResponse.From(a.Delivery!)).ToList(),
            Vehicle = vm.Vehicle == null ? null : new VehicleResponse
            {
                Plate = vm.Vehicle.PlateNumber,
                Type = $"{vm.Vehicle.Make} {vm.Vehicle.Model}",
                CapacityKg = vm.Vehicle.Capacity,
                Status = vm.Vehicle.Status.ToString()
            },
            Shifts = vm.Shifts.Select(ShiftResponse.From).ToList(),
            LicenseNumber = driver.LicenseNumber,
            LicenseExpiry = driver.LicenseExpiryDate,
            LicenseDaysLeft = vm.LicenseDaysLeft,
            LicenseWarning = driver.IsLicenseExpired ? "Expired" : driver.IsLicenseExpiringSoon ? "ExpiringSoon" : null,
            History = vm.History.Select(a => DriverDeliveryResponse.From(a.Delivery!)).ToList()
        });
    }

    /// <summary>My deliveries, newest first.</summary>
    [HttpGet("deliveries")]
    [ProducesResponseType(typeof(List<DriverDeliveryResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDeliveries()
    {
        var driver = await GetDriverAsync();
        if (driver == null) return NotLinked();

        var list = await _portal.GetMyDeliveriesAsync(driver.DriverId);
        return Ok(list.Select(a => DriverDeliveryResponse.From(a.Delivery!)).ToList());
    }

    /// <summary>My recent and upcoming shifts.</summary>
    [HttpGet("shifts")]
    [ProducesResponseType(typeof(List<ShiftResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetShifts()
    {
        var driver = await GetDriverAsync();
        if (driver == null) return NotLinked();

        var list = await _portal.GetMyShiftsAsync(driver.DriverId);
        return Ok(list.Select(ShiftResponse.From).ToList());
    }

    /// <summary>Start a delivery (Assigned to In transit).</summary>
    [HttpPost("deliveries/{id:int}/start")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<IActionResult> Start(int id) => Change(id, DeliveryStatus.InTransit, null);

    /// <summary>Mark a delivery as delivered.</summary>
    [HttpPost("deliveries/{id:int}/deliver")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<IActionResult> Deliver(int id) => Change(id, DeliveryStatus.Delivered, null);

    /// <summary>Mark a delivery as failed. A reason is required.</summary>
    [HttpPost("deliveries/{id:int}/fail")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<IActionResult> Fail(int id, FailDeliveryRequest request) => Change(id, DeliveryStatus.Failed, request.Reason);

    private async Task<IActionResult> Change(int id, DeliveryStatus target, string? reason)
    {
        var driver = await GetDriverAsync();
        if (driver == null) return NotLinked();

        var error = await _portal.UpdateStatusAsync(driver, id, target, _users.GetUserId(User)!, reason);
        return error == null ? NoContent() : Problem(statusCode: StatusCodes.Status400BadRequest, detail: error);
    }

    /// <summary>My recent vehicle issue reports.</summary>
    [HttpGet("issues")]
    [ProducesResponseType(typeof(List<IssueResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetIssues()
    {
        var driver = await GetDriverAsync();
        if (driver == null) return NotLinked();

        var list = await _portal.GetMyComplaintsAsync(driver.DriverId);
        return Ok(list.Select(IssueResponse.From).ToList());
    }

    /// <summary>Report a vehicle issue.</summary>
    [HttpPost("issues")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ReportIssue(DriverComplaintViewModel model)
    {
        var driver = await GetDriverAsync();
        if (driver == null) return NotLinked();

        var error = await _portal.SubmitComplaintAsync(driver, model);
        if (error != null)
        {
            ModelState.AddModelError(nameof(model.VehicleId), error);
            return ValidationProblem(ModelState);
        }
        return StatusCode(StatusCodes.Status201Created);
    }
}

public class FailDeliveryRequest
{
    [Required(ErrorMessage = "Please write why the delivery failed."), StringLength(500)]
    public string Reason { get; set; } = string.Empty;
}

public class DriverDeliveryResponse
{
    public int DeliveryId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string? CustomerName { get; set; }
    public string? CustomerPhone { get; set; }
    public string PickupAddress { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public string Items { get; set; } = string.Empty;
    public decimal WeightKg { get; set; }
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }

    public static DriverDeliveryResponse From(Delivery d)
    {
        var weight = d.Items.Sum(i => i.UnitWeight * i.Quantity);
        return new DriverDeliveryResponse
        {
            DeliveryId = d.DeliveryId,
            Number = FleetOps.Helpers.DeliveryDisplay.Number(d.DeliveryId),
            CustomerName = d.Customer?.FullName,
            CustomerPhone = d.Customer?.PhoneNumber,
            PickupAddress = d.PickupAddress,
            DeliveryAddress = d.DeliveryAddress,
            Items = string.Join(", ", d.Items.Select(i => $"{i.ItemName} x{i.Quantity}")),
            WeightKg = weight > 0 ? weight : d.RequiredCapacity,
            Priority = d.Priority.ToString(),
            Status = d.Status.ToString(),
            ScheduledDate = d.ScheduledDate
        };
    }
}

public class ShiftResponse
{
    public int ShiftId { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string Status { get; set; } = string.Empty;

    public static ShiftResponse From(DriverShift s) => new()
    {
        ShiftId = s.ShiftId, Start = s.StartTime, End = s.EndTime, Status = s.Status.ToString()
    };
}

public class VehicleResponse
{
    public string Plate { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public decimal CapacityKg { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class IssueResponse
{
    public int ComplaintId { get; set; }
    public string? VehiclePlate { get; set; }
    public string IssueType { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public static IssueResponse From(DriverComplaint c) => new()
    {
        ComplaintId = c.ComplaintId,
        VehiclePlate = c.Vehicle?.PlateNumber,
        IssueType = c.IssueType.ToString(),
        Severity = c.Severity.ToString(),
        Description = c.Description,
        Status = c.Status.ToString(),
        CreatedAt = c.CreatedAt
    };
}

public class DriverDashboardResponse
{
    public string DriverName { get; set; } = string.Empty;
    public DateTime Today { get; set; }
    public string EmploymentStatus { get; set; } = string.Empty;
    public int TodayCount { get; set; }
    public int CompletedToday { get; set; }
    public int Remaining { get; set; }
    public ShiftResponse? TodayShift { get; set; }
    public DriverDeliveryResponse? Current { get; set; }
    public List<DriverDeliveryResponse> TodayDeliveries { get; set; } = new();
    public VehicleResponse? Vehicle { get; set; }
    public List<ShiftResponse> Shifts { get; set; } = new();
    public string LicenseNumber { get; set; } = string.Empty;
    public DateOnly LicenseExpiry { get; set; }
    public int? LicenseDaysLeft { get; set; }
    /// <summary>"Expired", "ExpiringSoon" or null.</summary>
    public string? LicenseWarning { get; set; }
    public List<DriverDeliveryResponse> History { get; set; } = new();
}
