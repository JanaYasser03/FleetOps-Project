using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Accounts;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers;

[Authorize(Roles = FleetRoles.Admin)]
public class AdminController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IEmployeeService _employees;

    public AdminController(
        UserManager<ApplicationUser> userManager,
        IEmployeeService employees)
    {
        _userManager = userManager;
        _employees = employees;
    }

    [HttpGet]
    public IActionResult CreateEmployee() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateEmployee(CreateEmployeeViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await _employees.CreateAsync(model);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error);

            return View(model);
        }

        // Shown once, never stored.
        ViewBag.FullName = model.FullName;
        ViewBag.Email = model.Email;
        ViewBag.Role = model.SelectedRole;
        ViewBag.Password = result.GeneratedPassword;

        return View("EmployeeCreated");
    }

    [HttpGet]
    public async Task<IActionResult> Employees()
    {
        var employees = await _userManager.Users.ToListAsync();
        return View(employees);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleStatus(string id)
    {
        var employee = await _userManager.FindByIdAsync(id);

        if (employee == null)
            return NotFound();

        if (employee.Id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "You cannot deactivate your own account.";
            return RedirectToAction(nameof(Employees));
        }

        employee.IsActive = !employee.IsActive;

        var result = await _userManager.UpdateAsync(employee);

        TempData[result.Succeeded ? "Success" : "Error"] =
            result.Succeeded
                ? "Employee status updated successfully."
                : "Could not update employee status.";

        return RedirectToAction(nameof(Employees));
    }
}