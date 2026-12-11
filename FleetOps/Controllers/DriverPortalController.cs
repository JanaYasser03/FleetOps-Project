using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Portal;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FleetOps.Controllers;

/// <summary>Driver dashboard. A driver only ever sees and changes their own deliveries.</summary>
[Authorize(Roles = FleetRoles.Driver)]
[Route("driver")]
public class DriverPortalController : Controller
{
    private readonly IDriverPortalService _portal;
    private readonly UserManager<ApplicationUser> _users;

    public DriverPortalController(IDriverPortalService portal, UserManager<ApplicationUser> users)
    {
        _portal = portal;
        _users = users;
    }

    private async Task<Driver?> GetDriverAsync()
    {
        var userId = _users.GetUserId(User);
        return userId == null ? null : await _portal.GetDriverAsync(userId);
    }

    [HttpGet("")]
    public async Task<IActionResult> Index()
    {
        var driver = await GetDriverAsync();
        if (driver == null) return View("NotLinked");

        return View(await _portal.GetDashboardAsync(driver));
    }

    [HttpGet("deliveries")]
    public async Task<IActionResult> Deliveries()
    {
        var driver = await GetDriverAsync();
        if (driver == null) return View("NotLinked");

        return View(await _portal.GetMyDeliveriesAsync(driver.DriverId));
    }

    [HttpGet("shifts")]
    public async Task<IActionResult> Shifts()
    {
        var driver = await GetDriverAsync();
        if (driver == null) return View("NotLinked");

        return View(await _portal.GetMyShiftsAsync(driver.DriverId));
    }

    // ---------- delivery actions ----------

    [HttpPost("deliveries/{id:int}/start")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Start(int id) => Change(id, DeliveryStatus.InTransit, null, "Delivery started. Drive safely!");

    [HttpPost("deliveries/{id:int}/deliver")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Deliver(int id) => Change(id, DeliveryStatus.Delivered, null, "Delivery marked as delivered. Well done!");

    [HttpPost("deliveries/{id:int}/fail")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Fail(int id, string? reason) => Change(id, DeliveryStatus.Failed, reason, "Delivery marked as failed. The office was informed.");

    private async Task<IActionResult> Change(int id, DeliveryStatus target, string? reason, string success)
    {
        var driver = await GetDriverAsync();
        if (driver == null) return View("NotLinked");

        var error = await _portal.UpdateStatusAsync(driver, id, target, _users.GetUserId(User)!, reason);
        TempData[error == null ? "Success" : "Error"] = error ?? success;
        return RedirectToAction(nameof(Index));
    }

    // ---------- report an issue ----------

    [HttpGet("report-issue")]
    public async Task<IActionResult> ReportIssue()
    {
        var driver = await GetDriverAsync();
        if (driver == null) return View("NotLinked");

        var model = new DriverComplaintViewModel { VehicleId = await _portal.GetCurrentVehicleIdAsync(driver.DriverId) };
        await LoadFormDataAsync(driver, model);
        return View(model);
    }

    [HttpPost("report-issue")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportIssue(DriverComplaintViewModel model)
    {
        var driver = await GetDriverAsync();
        if (driver == null) return View("NotLinked");

        if (ModelState.IsValid)
        {
            var error = await _portal.SubmitComplaintAsync(driver, model);
            if (error == null)
            {
                TempData["Success"] = "Thank you. Your report was sent to the fleet team.";
                return RedirectToAction(nameof(ReportIssue));
            }
            ModelState.AddModelError(nameof(model.VehicleId), error);
        }

        await LoadFormDataAsync(driver, model);
        return View(model);
    }

    private async Task LoadFormDataAsync(Driver driver, DriverComplaintViewModel model)
    {
        var vehicles = await _portal.GetVehiclesAsync();
        ViewData["Vehicles"] = vehicles.Select(v => new SelectListItem(
            $"{v.PlateNumber} - {v.Make} {v.Model}", v.VehicleId.ToString(), v.VehicleId == model.VehicleId)).ToList();
        ViewData["MyComplaints"] = await _portal.GetMyComplaintsAsync(driver.DriverId);

        var assignments = await _portal.GetMyDeliveriesAsync(driver.DriverId);
        ViewData["Deliveries"] = assignments
            .Select(a => a.Delivery)
            .Where(d => d != null)
            .Select(d => new SelectListItem(
                $"#{d!.DeliveryId} - {d.ScheduledDate:dd MMM yyyy}",
                d.DeliveryId.ToString(),
                d.DeliveryId == model.DeliveryId))
            .ToList();
    }
}
