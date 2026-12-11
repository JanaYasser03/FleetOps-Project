using FleetOps.Data;
using FleetOps.Dtos.Request;
using FleetOps.Dtos.Response;
using FleetOps.Models;
using FleetOps.Services.Fleet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FleetOps.Controllers.Api;

[ApiController]
[Route("api/vehicle-documents")]
[Authorize(Roles = "Admin,FleetManager")]
public class VehicleDocumentsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IVehicleDocumentService _documents;

    public VehicleDocumentsApiController(ApplicationDbContext context, IVehicleDocumentService documents)
    {
        _context = context;
        _documents = documents;
    }

    [HttpGet]
    public async Task<ActionResult<List<VehicleDocumentDto>>> GetAll(
        int? vehicleId, DocumentType? type, int? expiringInDays)
    {
        var query = _context.VehicleDocuments
            .Include(d => d.Vehicle)
            .AsQueryable();

        if (vehicleId.HasValue)
        {
            query = query.Where(d => d.VehicleId == vehicleId.Value);
        }

        if (type.HasValue)
        {
            query = query.Where(d => d.DocumentType == type.Value);
        }

        if (expiringInDays.HasValue)
        {
            var limit = DateOnly.FromDateTime(DateTime.Today.AddDays(expiringInDays.Value));
            query = query.Where(d => d.ExpiryDate <= limit);
        }

        var documents = await query
            .OrderBy(d => d.ExpiryDate)
            .ToListAsync();

        return documents.Select(ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VehicleDocumentDto>> Get(int id)
    {
        var document = await _context.VehicleDocuments
            .Include(d => d.Vehicle)
            .FirstOrDefaultAsync(d => d.DocumentId == id);

        if (document == null) return NotFound();

        return ToDto(document);
    }

    [HttpPost]
    public async Task<ActionResult<VehicleDocumentDto>> Create(CreateVehicleDocumentDto input)
    {
        if (!await _context.Vehicles.AnyAsync(v => v.VehicleId == input.VehicleId))
        {
            ModelState.AddModelError(nameof(input.VehicleId), "There is no vehicle with this id.");
        }

        if (input.ExpiryDate < input.IssueDate)
        {
            ModelState.AddModelError(nameof(input.ExpiryDate), "Expiry date must be on or after the issue date.");
        }

        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var document = new VehicleDocument
        {
            VehicleId = input.VehicleId,
            DocumentType = input.DocumentType,
            DocumentNumber = input.DocumentNumber.Trim(),
            IssueDate = input.IssueDate,
            ExpiryDate = input.ExpiryDate,
            DocumentReference = input.DocumentReference
        };

        await _documents.CreateAsync(document);

        var created = await _context.VehicleDocuments
            .Include(d => d.Vehicle)
            .FirstAsync(d => d.DocumentId == document.DocumentId);

        return CreatedAtAction(nameof(Get), new { id = created.DocumentId }, ToDto(created));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateVehicleDocumentDto input)
    {
        var document = await _context.VehicleDocuments.FirstOrDefaultAsync(d => d.DocumentId == id);
        if (document == null) return NotFound();

        if (input.ExpiryDate < input.IssueDate)
        {
            ModelState.AddModelError(nameof(input.ExpiryDate), "Expiry date must be on or after the issue date.");
            return ValidationProblem(ModelState);
        }

        document.DocumentType = input.DocumentType;
        document.DocumentNumber = input.DocumentNumber.Trim();
        document.IssueDate = input.IssueDate;
        document.ExpiryDate = input.ExpiryDate;
        document.DocumentReference = input.DocumentReference;

        await _documents.UpdateAsync(document);

        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var document = await _context.VehicleDocuments.FirstOrDefaultAsync(d => d.DocumentId == id);
        if (document == null) return NotFound();

        await _documents.DeleteAsync(id);

        return NoContent();
    }


    private static VehicleDocumentDto ToDto(VehicleDocument document) => new()
    {
        DocumentId = document.DocumentId,
        VehicleId = document.VehicleId,
        VehiclePlateNumber = document.Vehicle?.PlateNumber,
        DocumentType = document.DocumentType,
        DocumentNumber = document.DocumentNumber,
        IssueDate = document.IssueDate,
        ExpiryDate = document.ExpiryDate,
        DocumentReference = document.DocumentReference,
        IsExpired = document.IsExpired,
        IsExpiringSoon = document.IsExpiringSoon
    };
}
