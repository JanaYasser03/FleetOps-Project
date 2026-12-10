using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Models.ViewModels;
using FleetOps.Security;
using FleetOps.Services;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers;

public class AccountController : Controller
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly IEmailService _emailService;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context,
        IEmailService emailService,
        ILogger<AccountController> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _context = context;
        _emailService = emailService;
        _logger = logger;
    }

    // CUSTOMER LOGIN

    [HttpGet]
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password)
    {
        var user = await _userManager.FindByEmailAsync(email);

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


    [HttpGet]
    public IActionResult EmployeeLogin()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EmployeeLogin(string email, string password)
    {
        var user = await _userManager.FindByEmailAsync(email);

        if (user == null || await _userManager.IsInRoleAsync(user, FleetRoles.Customer))
        {
            ViewBag.Error = "Invalid email or password.";
            return View();
        }

        if (!user.IsActive)
        {
            ViewBag.Error = "Your account has been deactivated.";
            return View();
        }

        var result = await _signInManager.PasswordSignInAsync(
            user.UserName!, password, false, false);

        if (result.Succeeded)
        {
            var dashboard = await ResolveDashboardAsync(user);

            return RedirectToAction(
                dashboard.Action,
                dashboard.Controller);
        }

        ViewBag.Error = "Invalid email or password.";
        return View();
    }

    // CUSTOMER REGISTRATION

    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(CustomerRegisterViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            IsActive = true
        };

        var createResult = await _userManager.CreateAsync(
            user, model.Password);

        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        var roleResult = await _userManager.AddToRoleAsync(user, FleetRoles.Customer);

        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);

            foreach (var error in roleResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        try
        {
            var customer = new Customer
            {
                FullName = model.FullName,
                Email = model.Email,
                PhoneNumber = model.PhoneNumber,
                Address = model.Address,
                UserId = user.Id
            };

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Your account has been created. You can now log in.";

            return RedirectToAction(nameof(Login));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Customer registration failed.");

            await _userManager.DeleteAsync(user);

            ModelState.AddModelError(
                string.Empty,
                "Registration could not be completed. Please try again.");

            return View(model);
        }
    }

    // LOGOUT

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();

        return RedirectToAction("Login", "Account");
    }

    // ACCESS DENIED

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    // CHANGE PASSWORD

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(
        ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return RedirectToAction(nameof(Login));

        var result = await _userManager.ChangePasswordAsync(
            user,
            model.CurrentPassword,
            model.NewPassword);

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        user.MustChangePassword = false;

        await _userManager.UpdateAsync(user);
        await _signInManager.RefreshSignInAsync(user);

        TempData["Success"] = "Password changed successfully.";

        var dashboard = await ResolveDashboardAsync(user);

        return RedirectToAction(
            dashboard.Action,
            dashboard.Controller);
    }

    // FORGOT PASSWORD

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);

        // Always show the same confirmation to avoid revealing whether
        // an email address has an account.
        if (user != null && user.IsActive)
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            var resetLink = Url.Action(
                nameof(ResetPassword),
                "Account",
                new { email = user.Email, token },
                Request.Scheme);

            try
            {
                await _emailService.SendEmailAsync(
                    user.Email!,
                    "FleetOps Password Reset",
                    $"<p>Click the link below to reset your password:</p>" +
                    $"<p><a href='{resetLink}'>Reset Password</a></p>" +
                    "<p>If you didn't request this, you can ignore this email.</p>");
            }
            catch (Exception ex)
            {
                // A broken mail server must not reveal whether the account exists.
                _logger.LogError(ex, "Could not send the password reset email for {Email}.", user.Email);
            }
        }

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
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(token))
        {
            return BadRequest("Invalid reset link.");
        }

        return View(new ResetPasswordViewModel
        {
            Email = email,
            Token = token
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);

        if (user == null || !user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Invalid password reset request.");
            return View(model);
        }

        var result = await _userManager.ResetPasswordAsync(
            user,
            model.Token,
            model.NewPassword
        );

        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return View(model);
        }

        return RedirectToAction(nameof(ResetPasswordConfirmation));
    }

    [HttpGet]
    public IActionResult ResetPasswordConfirmation()
    {
        return View();
    }

    private async Task<(string Controller, string Action)> ResolveDashboardAsync(
        ApplicationUser user)
    {
        if (await _userManager.IsInRoleAsync(user, FleetRoles.Driver))
        {
            return (
                DashboardRoutes.DriverController,
                DashboardRoutes.DriverAction
            );
        }

        if (await _userManager.IsInRoleAsync(user, FleetRoles.Customer))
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
