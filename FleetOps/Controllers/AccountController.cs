
using FleetOps.Models;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using FleetOps.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        ILogger<AccountController> logger)
    {
        _signInManager = signInManager;
        _logger = logger;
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

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var userManager = _signInManager.UserManager;
        var user = await userManager.GetUserAsync(User);

        if (user == null)
            return RedirectToAction(nameof(Login));

        var result = await userManager.ChangePasswordAsync(
            user,
            model.CurrentPassword,
            model.NewPassword
        );

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        user.MustChangePassword = false;

        await userManager.UpdateAsync(user);
        await _signInManager.RefreshSignInAsync(user);

        TempData["Success"] = "Password changed successfully.";

        var dashboard = await ResolveDashboardAsync(user);
        return RedirectToAction(dashboard.Action, dashboard.Controller);
    }

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var users = _signInManager.UserManager;
        var user = await users.FindByEmailAsync(model.Email);

        if (user != null && user.IsActive)
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);

            var link = Url.Action(
                nameof(ResetPassword),
                "Account",
                new { email = user.Email, token },
                Request.Scheme
            );

            // DEV ONLY: will be replaced by a real email later.
            _logger.LogWarning(
                "Password reset link for {Email}: {Link}",
                user.Email,
                link
            );
        }

        // Same answer whether the email exists or not.
        return RedirectToAction(nameof(ForgotPasswordConfirmation));
    }

    [HttpGet]
    public IActionResult ForgotPasswordConfirmation()
    {
        return View();
    }

    [HttpGet]
    public IActionResult ResetPassword(string? email, string? token)
    {
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
            return BadRequest("Invalid reset link.");

        return View(new ResetPasswordViewModel
        {
            Email = email,
            Token = token
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var users = _signInManager.UserManager;
        var user = await users.FindByEmailAsync(model.Email);

        if (user == null)
        {
            ModelState.AddModelError(
                string.Empty,
                "Invalid password reset request."
            );

            return View(model);
        }

        var result = await users.ResetPasswordAsync(
            user,
            model.Token,
            model.NewPassword
        );

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description
                );
            }

            return View(model);
        }

        TempData["Success"] = "Your password has been reset successfully.";

        return RedirectToAction(nameof(Login));
    }

    private async Task<(string Controller, string Action)> ResolveDashboardAsync(
        ApplicationUser user)
    {
        if (await _signInManager.UserManager.IsInRoleAsync(
            user,
            FleetRoles.Driver))
        {
            return (
                DashboardRoutes.DriverController,
                DashboardRoutes.DriverAction
            );
        }

        if (await _signInManager.UserManager.IsInRoleAsync(
            user,
            FleetRoles.Customer))
        {
            return (
                DashboardRoutes.CustomerController,
                DashboardRoutes.CustomerAction
            );
        }

        switch (user.AccountType)
        {
            case AccountType.Driver:
                return (
                    DashboardRoutes.DriverController,
                    DashboardRoutes.DriverAction
                );

            case AccountType.Customer:
                return (
                    DashboardRoutes.CustomerController,
                    DashboardRoutes.CustomerAction
                );
        }

        return (
            DashboardRoutes.StaffController,
            DashboardRoutes.StaffAction
        );
    }
}
