using FleetOps.Data;
using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models.ViewModels;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services;
using FleetOps.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/account")]
public class AccountApiController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly ApplicationDbContext _db;
    private readonly ILogger<AccountApiController> _logger;
    private readonly IWebHostEnvironment _env;
    private readonly IEmailService _email;

    public AccountApiController(
        UserManager<ApplicationUser> users,
        SignInManager<ApplicationUser> signIn,
        ApplicationDbContext db,
        ILogger<AccountApiController> logger,
        IWebHostEnvironment env,
        IEmailService email)
    {
        _users = users;
        _signIn = signIn;
        _db = db;
        _logger = logger;
        _env = env;
        _email = email;
    }

    /// <summary>Returns the current authentication status and user info.</summary>
    [HttpGet("me")]
    [AllowAnonymous]
    public async Task<ActionResult<AccountStatusDto>> Me()
    {
        if (User.Identity?.IsAuthenticated != true)
            return new AccountStatusDto { IsAuthenticated = false };

        var user = await _users.GetUserAsync(User);
        if (user is null)
            return new AccountStatusDto { IsAuthenticated = false };

        return await BuildStatusAsync(user);
    }

    /// <summary>Signs in with email and password and issues the auth cookie (use it to test the other endpoints in Swagger).</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AccountStatusDto>> Login(LoginDto input)
    {
        var user = await _users.FindByEmailAsync(input.Email.Trim());
        if (user is null || !user.IsActive)
            return Unauthorized(new { message = "Invalid email or password." });

        var result = await _signIn.PasswordSignInAsync(
            user, input.Password, input.RememberMe, lockoutOnFailure: false);

        if (!result.Succeeded)
            return Unauthorized(new { message = "Invalid email or password." });

        return await BuildStatusAsync(user);
    }

    /// <summary>Signs out the current user.</summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return Ok(new { message = "Logged out successfully." });
    }

    /// <summary>Changes the password of the logged-in user (also clears the "must change password" flag).</summary>
    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordDto input)
    {
        var user = await _users.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var result = await _users.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError(string.Empty, e.Description);
            return ValidationProblem(ModelState);
        }

        user.MustChangePassword = false;
        await _users.UpdateAsync(user);
        await _signIn.RefreshSignInAsync(user);

        return Ok(new { message = "Password changed successfully." });
    }

    /// <summary>Registers a new customer account.</summary>
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register(CustomerRegisterViewModel input)
    {
        var user = new ApplicationUser
        {
            UserName = input.Email.Trim(),
            Email = input.Email.Trim(),
            FullName = input.FullName.Trim(),
            IsActive = true,
            AccountType = AccountType.Customer
        };

        var createResult = await _users.CreateAsync(user, input.Password);
        if (!createResult.Succeeded)
        {
            foreach (var e in createResult.Errors)
                ModelState.AddModelError(string.Empty, e.Description);
            return ValidationProblem(ModelState);
        }

        var roleResult = await _users.AddToRoleAsync(user, FleetRoles.Customer);
        if (!roleResult.Succeeded)
        {
            await _users.DeleteAsync(user);
            foreach (var e in roleResult.Errors)
                ModelState.AddModelError(string.Empty, e.Description);
            return ValidationProblem(ModelState);
        }

        try
        {
            _db.Customers.Add(new Customer
            {
                FullName = input.FullName.Trim(),
                Email = input.Email.Trim(),
                PhoneNumber = input.PhoneNumber.Trim(),
                Address = input.Address.Trim(),
                ApplicationUserId = user.Id
            });
            await _db.SaveChangesAsync();
            return StatusCode(StatusCodes.Status201Created, new { message = "Your account has been created. You can now log in." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Customer registration failed.");
            await _users.DeleteAsync(user);
            return Problem(statusCode: StatusCodes.Status500InternalServerError, title: "Registration could not be completed. Please try again.");
        }
    }

    /// <summary>Starts a password reset. Always answers the same, whether the email exists or not. (Dev: the link is written to the server console.)</summary>
    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordDto input)
    {
        var user = await _users.FindByEmailAsync(input.Email.Trim());

        if (user is not null && user.IsActive)
        {
            var token = await _users.GeneratePasswordResetTokenAsync(user);
            var link = $"{Request.Scheme}://{Request.Host}/#/reset-password?email={Uri.EscapeDataString(user.Email ?? "")}&token={Uri.EscapeDataString(token)}";

            try
            {
                await _email.SendEmailAsync(
                    user.Email!,
                    "Reset your FleetOps password",
                    $"<p>Use this link to set a new password:</p><p><a href=\"{link}\">Reset my password</a></p>");
            }
            catch (Exception ex)
            {
                // No SMTP in a demo: keep the link in the log so the flow can still be tested,
                // but never hand it back in the response.
                _logger.LogWarning(ex, "Could not send the password reset email to {Email}. Link: {Link}", user.Email, link);
            }
        }

        return Ok(new { message = "If an account exists for that email, a reset link has been sent." });
    }

    /// <summary>Sets a new password using the token from the reset link.</summary>
    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> ResetPassword(ResetPasswordDto input)
    {
        var user = await _users.FindByEmailAsync(input.Email.Trim());
        if (user is null)
            return BadRequest(new { message = "Invalid or expired reset token." });

        var result = await _users.ResetPasswordAsync(user, input.Token, input.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors)
                ModelState.AddModelError(string.Empty, e.Description);
            return ValidationProblem(ModelState);
        }

        user.MustChangePassword = false;
        await _users.UpdateAsync(user);

        return Ok(new { message = "Password has been reset." });
    }

    private async Task<AccountStatusDto> BuildStatusAsync(ApplicationUser user) => new()
    {
        IsAuthenticated = true,
        UserId = user.Id,
        Email = user.Email,
        FullName = user.FullName,
        MustChangePassword = user.MustChangePassword,
        Roles = await _users.GetRolesAsync(user)
    };
}