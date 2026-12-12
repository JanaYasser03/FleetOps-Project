using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using FleetOps.Security;
using FleetOps.Services.Customers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/customers")]
[Produces("application/json")]
[Authorize(Roles = FleetRoles.StaffRoles)]
public class CustomersApiController : ControllerBase
{
    private readonly ICustomerService _customers;

    public CustomersApiController(ICustomerService customers) => _customers = customers;

    [HttpGet]
    [ProducesResponseType(typeof(List<CustomerApiResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CustomerApiResponse>>> GetAll(string? search)
    {
        var customers = await _customers.GetAllAsync(search);
        return customers.Select(ToResponse).ToList();
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CustomerApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerApiResponse>> Get(int id)
    {
        var customer = await _customers.GetByIdAsync(id);
        if (customer is null) return NotFound();
        return ToResponse(customer);
    }

    [HttpGet("{id:int}/deliveries")]
    [ProducesResponseType(typeof(List<CustomerDeliveryApiResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<CustomerDeliveryApiResponse>>> Deliveries(int id)
    {
        var deliveries = await _customers.GetDeliveriesAsync(id);
        if (deliveries is null) return NotFound();

        return deliveries.Select(d => new CustomerDeliveryApiResponse
        {
            DeliveryId = d.DeliveryId,
            PickupAddress = d.PickupAddress,
            DeliveryAddress = d.DeliveryAddress,
            ScheduledDate = d.ScheduledDate,
            Status = d.Status,
            Priority = d.Priority
        }).ToList();
    }

    [HttpPost]
    [ProducesResponseType(typeof(CustomerApiResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CustomerApiResponse>> Create(CustomerApiRequest input)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        if (await _customers.PhoneExistsAsync(input.PhoneNumber))
        {
            ModelState.AddModelError(nameof(CustomerApiRequest.PhoneNumber), "A customer with this phone number already exists.");
            return ValidationProblem(ModelState);
        }

        if (!string.IsNullOrWhiteSpace(input.Password) && string.IsNullOrWhiteSpace(input.Email))
        {
            ModelState.AddModelError(nameof(CustomerApiRequest.Email), "Email is required when setting a password.");
            return ValidationProblem(ModelState);
        }

        var (succeeded, errors, customer) = await _customers.CreateAsync(
            input.FullName, input.PhoneNumber, input.Email, input.Address, input.Password);

        if (!succeeded)
        {
            foreach (var e in errors)
                ModelState.AddModelError(string.Empty, e);
            return ValidationProblem(ModelState);
        }

        return CreatedAtAction(nameof(Get), new { id = customer!.CustomerId }, ToResponse(customer));
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, CustomerApiRequest input)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var (found, phoneConflict, _) = await _customers.UpdateAsync(
            id, input.FullName, input.PhoneNumber, input.Email, input.Address);

        if (!found) return NotFound();

        if (phoneConflict)
        {
            ModelState.AddModelError(nameof(CustomerApiRequest.PhoneNumber), "A customer with this phone number already exists.");
            return ValidationProblem(ModelState);
        }

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var (found, hasDeliveries) = await _customers.DeleteAsync(id);
        if (!found) return NotFound();
        if (hasDeliveries)
            return Conflict(new { message = "This customer has deliveries and cannot be deleted." });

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
