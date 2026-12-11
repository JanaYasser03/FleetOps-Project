using System.ComponentModel.DataAnnotations;
using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/customers")]
[Produces("application/json")]
[Authorize(Roles = FleetRoles.StaffRoles)]
public class CustomersApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;

    public CustomersApiController(ApplicationDbContext db, UserManager<ApplicationUser> users)
    {
        _db = db;
        _users = users;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<CustomerApiResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CustomerApiResponse>>> GetAll(string? search)
    {
        var query = _db.Customers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(c => c.FullName.Contains(text)
                || c.PhoneNumber.Contains(text)
                || (c.Email != null && c.Email.Contains(text)));
        }

        var customers = await query.OrderBy(c => c.FullName).ToListAsync();
        return customers.Select(ToResponse).ToList();
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CustomerApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerApiResponse>> Get(int id)
    {
        var customer = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == id);
        if (customer is null) return NotFound();
        return ToResponse(customer);
    }

    [HttpGet("{id:int}/deliveries")]
    [ProducesResponseType(typeof(List<CustomerDeliveryApiResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<CustomerDeliveryApiResponse>>> Deliveries(int id)
    {
        if (!await _db.Customers.AnyAsync(c => c.CustomerId == id)) return NotFound();

        return await _db.Deliveries.AsNoTracking()
            .Where(d => d.CustomerId == id)
            .OrderByDescending(d => d.ScheduledDate)
            .Select(d => new CustomerDeliveryApiResponse
            {
                DeliveryId = d.DeliveryId,
                PickupAddress = d.PickupAddress,
                DeliveryAddress = d.DeliveryAddress,
                ScheduledDate = d.ScheduledDate,
                Status = d.Status,
                Priority = d.Priority
            })
            .ToListAsync();
    }

    [HttpPost]
    [ProducesResponseType(typeof(CustomerApiResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CustomerApiResponse>> Create(CustomerApiRequest input)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var phone = input.PhoneNumber.Trim();

        if (await _db.Customers.AnyAsync(c => c.PhoneNumber == phone))
        {
            ModelState.AddModelError(nameof(CustomerApiRequest.PhoneNumber), "A customer with this phone number already exists.");
            return ValidationProblem(ModelState);
        }

        var email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim();
        string? appUserId = null;

        if (!string.IsNullOrWhiteSpace(input.Password))
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                ModelState.AddModelError(nameof(CustomerApiRequest.Email), "Email is required when setting a password.");
                return ValidationProblem(ModelState);
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = input.FullName.Trim(),
                PhoneNumber = phone,
                EmailConfirmed = true,
                IsActive = true,
                MustChangePassword = true,
                AccountType = AccountType.Customer
            };

            var created = await _users.CreateAsync(user, input.Password);
            if (!created.Succeeded)
            {
                foreach (var e in created.Errors)
                    ModelState.AddModelError(string.Empty, e.Description);
                return ValidationProblem(ModelState);
            }

            var roleRes = await _users.AddToRoleAsync(user, FleetRoles.Customer);
            if (!roleRes.Succeeded)
            {
                await _users.DeleteAsync(user);
                foreach (var e in roleRes.Errors)
                    ModelState.AddModelError(string.Empty, e.Description);
                return ValidationProblem(ModelState);
            }

            appUserId = user.Id;
        }

        var customer = new Customer
        {
            FullName = input.FullName.Trim(),
            PhoneNumber = phone,
            Email = email,
            Address = input.Address.Trim(),
            ApplicationUserId = appUserId,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            _db.Customers.Add(customer);
            await _db.SaveChangesAsync();
        }
        catch
        {
            if (appUserId is not null)
            {
                var u = await _users.FindByIdAsync(appUserId);
                if (u is not null) await _users.DeleteAsync(u);
            }
            throw;
        }

        return CreatedAtAction(nameof(Get), new { id = customer.CustomerId }, ToResponse(customer));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, CustomerApiRequest input)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer is null) return NotFound();

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var phone = input.PhoneNumber.Trim();

        if (await _db.Customers.AnyAsync(c => c.CustomerId != id && c.PhoneNumber == phone))
        {
            ModelState.AddModelError(nameof(CustomerApiRequest.PhoneNumber), "A customer with this phone number already exists.");
            return ValidationProblem(ModelState);
        }

        customer.FullName = input.FullName.Trim();
        customer.PhoneNumber = phone;
        customer.Email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim();
        customer.Address = input.Address.Trim();

        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var customer = await _db.Customers.FindAsync(id);
        if (customer is null) return NotFound();

        if (await _db.Deliveries.AnyAsync(d => d.CustomerId == id))
            return Conflict(new { message = "This customer has deliveries and cannot be deleted." });

        _db.Customers.Remove(customer);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static CustomerApiResponse ToResponse(Customer customer) => new()
    {
        CustomerId = customer.CustomerId,
        FullName = customer.FullName,
        PhoneNumber = customer.PhoneNumber,
        Email = customer.Email,
        Address = customer.Address,
        CreatedAt = customer.CreatedAt
    };
}

public class CustomerApiRequest
{
    [Required, StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, Phone, StringLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }

    [Required, StringLength(300)]
    public string Address { get; set; } = string.Empty;

    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters.")]
    public string? Password { get; set; }
}

public class CustomerApiResponse
{
    public int CustomerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Address { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class CustomerDeliveryApiResponse
{
    public int DeliveryId { get; set; }
    public string PickupAddress { get; set; } = string.Empty;
    public string DeliveryAddress { get; set; } = string.Empty;
    public DateTime ScheduledDate { get; set; }
    public DeliveryStatus Status { get; set; }
    public DeliveryPriority Priority { get; set; }
}
