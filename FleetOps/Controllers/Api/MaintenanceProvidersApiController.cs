using System.ComponentModel.DataAnnotations;
using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetOps.Controllers.Api;

/// <summary>Maintenance service providers (garages and workshops).</summary>
[ApiController]
[Route("api/maintenance-providers")]
[Produces("application/json")]
[Authorize(Roles = "Admin,FleetManager")]
public class MaintenanceProvidersApiController : ControllerBase
{
    private readonly IMaintenanceProviderService _providers;

    public MaintenanceProvidersApiController(IMaintenanceProviderService providers) => _providers = providers;

    /// <summary>List maintenance providers with optional text search.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<MaintenanceProviderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<MaintenanceProviderResponse>>> GetAll(string? search)
    {
        var list = await _providers.GetAllAsync(search);
        return list.Select(ToResponse).ToList();
    }

    /// <summary>Get a single maintenance provider by ID.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(MaintenanceProviderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaintenanceProviderResponse>> Get(int id)
    {
        var provider = await _providers.GetByIdAsync(id);
        if (provider is null) return NotFound();
        return ToResponse(provider);
    }

    /// <summary>Create a maintenance provider.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(MaintenanceProviderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MaintenanceProviderResponse>> Create(MaintenanceProviderRequest input)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var provider = new MaintenanceProvider
        {
            Name = input.Name.Trim(),
            ContactPerson = input.ContactPerson?.Trim(),
            PhoneNumber = input.PhoneNumber.Trim(),
            Email = input.Email?.Trim(),
            Address = input.Address?.Trim(),
            IsActive = input.IsActive
        };

        await _providers.CreateAsync(provider);
        return CreatedAtAction(nameof(Get), new { id = provider.ProviderId }, ToResponse(provider));
    }

    /// <summary>Update a maintenance provider.</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, MaintenanceProviderRequest input)
    {
        var existing = await _providers.GetByIdAsync(id);
        if (existing is null) return NotFound();

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var updated = new MaintenanceProvider
        {
            ProviderId = id,
            Name = input.Name.Trim(),
            ContactPerson = input.ContactPerson?.Trim(),
            PhoneNumber = input.PhoneNumber.Trim(),
            Email = input.Email?.Trim(),
            Address = input.Address?.Trim(),
            IsActive = input.IsActive
        };

        await _providers.UpdateAsync(updated);
        return NoContent();
    }

    /// <summary>Delete a maintenance provider (fails with 409 if maintenance records reference it).</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var existing = await _providers.GetByIdAsync(id);
        if (existing is null) return NotFound();

        if (!await _providers.DeleteAsync(id))
            return Conflict(new { message = "This provider cannot be deleted because maintenance records use it." });

        return NoContent();
    }

    private static MaintenanceProviderResponse ToResponse(MaintenanceProvider p) => new()
    {
        ProviderId = p.ProviderId,
        Name = p.Name,
        ContactPerson = p.ContactPerson,
        PhoneNumber = p.PhoneNumber,
        Email = p.Email,
        Address = p.Address,
        IsActive = p.IsActive,
        CreatedAt = p.CreatedAt
    };
}

public class MaintenanceProviderRequest
{
    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(100)]
    public string? ContactPerson { get; set; }

    [Required, Phone, StringLength(30)]
    public string PhoneNumber { get; set; } = string.Empty;

    [EmailAddress, StringLength(256)]
    public string? Email { get; set; }

    [StringLength(300)]
    public string? Address { get; set; }

    public bool IsActive { get; set; } = true;
}

public class MaintenanceProviderResponse
{
    public int ProviderId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ContactPerson { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}
