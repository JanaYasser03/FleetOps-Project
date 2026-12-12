using FleetOps.Business.Dtos;
using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Portal;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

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
        return Ok(list.Select(a =>
        {
            var dto = DriverDeliveryResponse.From(a.Delivery!);
            dto.VehicleId = a.VehicleId;
            dto.VehiclePlate = a.Vehicle?.PlateNumber;
            return dto;
        }).ToList());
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
    public async Task<IActionResult> ReportIssue(DriverComplaintRequest model)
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
