using System.ComponentModel.DataAnnotations;
using FleetOps.Data;
using FleetOps.Models;
using FleetOps.Security;
using Microsoft.AspNetCore.Authorization;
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
    public CustomersApiController(ApplicationDbContext db) => _db = db;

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

        var customer = new Customer
        {
            FullName = input.FullName.Trim(),
            PhoneNumber = phone,
            Email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim(),
            Address = input.Address.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();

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
