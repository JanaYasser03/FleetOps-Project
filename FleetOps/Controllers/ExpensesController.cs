using System.Security.Claims;
using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace FleetOps.Controllers;

[Authorize(Roles = "Admin,FleetManager")]
public class ExpensesController : Controller
{
    private readonly IExpenseService _expenses;
    private readonly IVehicleService _vehicles;
    private readonly IDriverService _drivers;

    public ExpensesController(IExpenseService expenses, IVehicleService vehicles, IDriverService drivers)
    {
        _expenses = expenses;
        _vehicles = vehicles;
        _drivers = drivers;
    }

    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Search"] = search;
        return View(await _expenses.GetAllAsync(search));
    }

    public async Task<IActionResult> Create()
    {
        await LoadListsAsync();
        return View(new Expense { ExpenseDate = FleetRules.Today });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("VehicleId,DriverId,DeliveryId,ExpenseType,Amount,ExpenseDate,Description")] Expense expense)
    {
        expense.RecordedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        ModelState.Remove(nameof(Expense.RecordedByUserId));

        if (!ModelState.IsValid)
        {
            await LoadListsAsync();
            return View(expense);
        }

        await _expenses.CreateAsync(expense);
        TempData["Success"] = "Expense added successfully.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var expense = await _expenses.GetByIdAsync(id);
        if (expense == null) return NotFound();

        await LoadListsAsync();
        return View(expense);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,
        [Bind("ExpenseId,VehicleId,DriverId,DeliveryId,ExpenseType,Amount,ExpenseDate,Description")] Expense expense)
    {
        if (id != expense.ExpenseId) return NotFound();

        ModelState.Remove(nameof(Expense.RecordedByUserId));

        if (!ModelState.IsValid)
        {
            await LoadListsAsync();
            return View(expense);
        }

        await _expenses.UpdateAsync(expense);
        TempData["Success"] = "Expense updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await _expenses.DeleteAsync(id);
        TempData["Success"] = "Expense deleted.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadListsAsync()
    {
        var vehicles = await _vehicles.GetAllAsync(null, null);
        var drivers = await _drivers.GetAllAsync(null, null);

        ViewData["Vehicles"] = vehicles
            .Select(v => new SelectListItem($"{v.PlateNumber} - {v.Make} {v.Model}", v.VehicleId.ToString()))
            .ToList();

        ViewData["Drivers"] = drivers
            .Select(d => new SelectListItem(d.FullName, d.DriverId.ToString()))
            .ToList();
    }
}