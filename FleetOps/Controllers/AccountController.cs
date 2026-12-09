using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(
        SignInManager<ApplicationUser> signInManager)
    {
        _signInManager = signInManager;
    }

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password)
    {
        var user = await _signInManager.UserManager
            .FindByEmailAsync(email);

        if (user == null)
        {
            ViewBag.Error = "Invalid email or password.";
            return View();
        }


        if (!user.IsActive)
        {
            ViewBag.Error = "Your account has been deactivated. Contact your administrator.";
            return View();
        }

        var result = await _signInManager.PasswordSignInAsync(
            user.UserName!,
            password,
            isPersistent: false,
            lockoutOnFailure: false
        );

        if (result.Succeeded)
        {
            // Each account type goes to its own dashboard: staff, driver or customer.
            var dashboard = await ResolveDashboardAsync(user);
            return RedirectToAction(dashboard.Action, dashboard.Controller);
        }

        ViewBag.Error = "Invalid email or password.";

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();

        return RedirectToAction("Login", "Account");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // ----- private helpers -----

    // The controller names live in DashboardRoutes, so moving the driver or customer
    // dashboard later is a one-line change there.
    private async Task<(string Controller, string Action)> ResolveDashboardAsync(ApplicationUser user)
    {
        switch (user.AccountType)
        {
            case AccountType.Driver:
                return (DashboardRoutes.DriverController, DashboardRoutes.DriverAction);

            case AccountType.Customer:
                return (DashboardRoutes.CustomerController, DashboardRoutes.CustomerAction);
        }

        // Accounts that existed before AccountType was added are Staff, so the role is
        // checked as well: a user in the Driver or Customer role still lands correctly.
        if (await _signInManager.UserManager.IsInRoleAsync(user, FleetRoles.Driver))
        {
            return (DashboardRoutes.DriverController, DashboardRoutes.DriverAction);
        }

        if (await _signInManager.UserManager.IsInRoleAsync(user, FleetRoles.Customer))
        {
            return (DashboardRoutes.CustomerController, DashboardRoutes.CustomerAction);
        }

        return (DashboardRoutes.StaffController, DashboardRoutes.StaffAction);
    }
}
