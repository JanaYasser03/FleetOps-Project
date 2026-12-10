using FleetOps.Data;
using FleetOps.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using FleetOps.Security;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.StaffRoles)]
public class ExpensesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public ExpensesController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index(string? search)
    {
        var expenses = _context.Expenses
            .Include(e => e.Vehicle)
            .Include(e => e.Driver)
            .Include(e => e.Delivery)
            .Include(e => e.ApplicationUser)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            expenses = expenses.Where(e =>
                e.ExpenseType.Contains(search) ||
                (e.Description != null && e.Description.Contains(search)));
        }

        ViewData["Search"] = search;

        var list = await expenses
            .OrderByDescending(e => e.ExpenseDate)
            .ToListAsync();

        var monthStart = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);

        ViewData["TotalAmount"] = list.Sum(e => e.Amount);
        ViewData["MonthAmount"] = list
            .Where(e => e.ExpenseDate >= monthStart && e.ExpenseDate < monthStart.AddMonths(1))
            .Sum(e => e.Amount);
        ViewData["ByType"] = list
            .GroupBy(e => e.ExpenseType)
            .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

        return View(list);
    }

    public async Task<IActionResult> Details(int id)
    {
        var expense = await _context.Expenses
            .Include(e => e.Vehicle)
            .Include(e => e.Driver)
            .Include(e => e.Delivery)
            .Include(e => e.ApplicationUser)
            .FirstOrDefaultAsync(e => e.ExpenseID == id);

        if (expense == null)
            return NotFound();

        return View(expense);
    }

    public async Task<IActionResult> Create()
    {
        await LoadDropdowns();
        return View(new Expense { ExpenseDate = DateTime.Today });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Expense expense)
    {
        expense.ApplicationUserID = _userManager.GetUserId(User)!;

        await ValidateRefsAsync(expense);

        if (!ModelState.IsValid)
        {
            await LoadDropdowns(expense);
            return View(expense);
        }

        _context.Expenses.Add(expense);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Expense added successfully.";

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var expense = await _context.Expenses.FindAsync(id);

        if (expense == null)
            return NotFound();

        await LoadDropdowns(expense);
        return View(expense);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Expense expense)
    {
        if (id != expense.ExpenseID)
            return NotFound();

        var existingExpense = await _context.Expenses.FindAsync(id);

        if (existingExpense == null)
            return NotFound();

        await ValidateRefsAsync(expense);

        if (!ModelState.IsValid)
        {
            await LoadDropdowns(expense);
            return View(expense);
        }

        existingExpense.VehicleID = expense.VehicleID;
        existingExpense.DriverID = expense.DriverID;
        existingExpense.DeliveryID = expense.DeliveryID;
        existingExpense.ExpenseType = expense.ExpenseType;
        existingExpense.Amount = expense.Amount;
        existingExpense.ExpenseDate = expense.ExpenseDate;
        existingExpense.Description = expense.Description;

        await _context.SaveChangesAsync();

        TempData["Success"] = "Expense updated successfully.";

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var expense = await _context.Expenses.FindAsync(id);

        if (expense == null)
            return NotFound();

        _context.Expenses.Remove(expense);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Expense deleted successfully.";

        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateRefsAsync(Expense expense)
    {
        if (!await _context.Vehicles.AnyAsync(v => v.VehicleId == expense.VehicleID))
        {
            ModelState.Remove(nameof(Expense.VehicleID));
            ModelState.AddModelError(nameof(Expense.VehicleID), "Please select a vehicle.");
        }

        if (!await _context.Drivers.AnyAsync(d => d.DriverId == expense.DriverID))
        {
            ModelState.Remove(nameof(Expense.DriverID));
            ModelState.AddModelError(nameof(Expense.DriverID), "Please select a driver.");
        }

        if (!await _context.Deliveries.AnyAsync(d => d.DeliveryId == expense.DeliveryID))
        {
            ModelState.Remove(nameof(Expense.DeliveryID));
            ModelState.AddModelError(nameof(Expense.DeliveryID), "Please select a delivery.");
        }
    }

    private async Task LoadDropdowns(Expense? expense = null)
    {
        ViewBag.Vehicles = new SelectList(
            await _context.Vehicles.ToListAsync(),
            "VehicleId", "PlateNumber", expense?.VehicleID);

        ViewBag.Drivers = new SelectList(
            await _context.Drivers.ToListAsync(),
            "DriverId", "FullName", expense?.DriverID);

        ViewBag.Deliveries = new SelectList(
            await _context.Deliveries.ToListAsync(),
            "DeliveryId", "DeliveryAddress", expense?.DeliveryID);
    }
}
